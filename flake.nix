{
  inputs = {
    nixpkgs.url = "github:NixOS/nixpkgs/nixos-26.05";
    flake-parts.url = "github:hercules-ci/flake-parts";
    treefmt-nix = {
      url = "github:numtide/treefmt-nix";
      inputs.nixpkgs.follows = "nixpkgs";
    };
  };

  outputs =
    inputs@{
      flake-parts,
      treefmt-nix,
      ...
    }:
    flake-parts.lib.mkFlake { inherit inputs; } {
      imports = [
        treefmt-nix.flakeModule
      ];

      systems = [
        "x86_64-linux"
      ];

      perSystem =
        {
          config,
          pkgs,
          lib,
          ...
        }:
        let
          # F#アナライザーのCLIツール。
          # nixpkgsに存在しないためNuGetから直接パッケージ化する。
          # MSBuildのAnalyzeFSharpProjectターゲットは`dotnet fsharp-analyzers`を起動し、
          # それはdotnet CLIのツール解決でPATH上の`dotnet-fsharp-analyzers`に解決されるため、
          # そのコマンド名の別名も一緒に置く。
          #
          # CLIはBluePromptRfc.Analyzersが参照するFSharp.Analyzers.SDKと同じ版である必要があるため、
          # 版はdeps.jsonに記録されたSDKの版から導いて二重管理を避ける。
          # ツールのパッケージはfetch-depsの対象にならないので、
          # hashはupdate-depsがfsharp-analyzers.jsonへ書き出したものを使う。
          # SDKだけが上がってhashが古いまま残った時は、
          # 分かりにくいhashの不一致ではなく評価時にここで止める。
          fsharp-analyzers =
            let
              sdk = lib.findFirst (
                dep: dep.pname == "FSharp.Analyzers.SDK"
              ) (throw "deps.jsonにFSharp.Analyzers.SDKがありません。") (lib.importJSON ./deps.json);
              cli = lib.importJSON ./fsharp-analyzers.json;
            in
            assert lib.assertMsg (cli.version == sdk.version) ''
              fsharp-analyzers.jsonの版がdeps.jsonのFSharp.Analyzers.SDKの版と一致しません。
              `nix run .#update-deps`で再生成してください。
              fsharp-analyzers.json: ${cli.version}
              deps.json: ${sdk.version}'';
            pkgs.buildDotnetGlobalTool {
              pname = "fsharp-analyzers";
              inherit (cli) version;
              nugetHash = cli.hash;
              dotnet-sdk = pkgs.dotnet-sdk_10;
              dotnet-runtime = pkgs.dotnet-sdk_10;
              # binのラッパーはfixupフェーズのdotnetFixupHookが作るため、
              # 別名のリンクはその後に張る。
              postFixup = ''
                ln -s $out/bin/fsharp-analyzers $out/bin/dotnet-fsharp-analyzers
              '';
            };

          blue-prompt-rfc = pkgs.buildDotnetModule {
            pname = "blue-prompt-rfc";
            # 外部に配布しないプログラムなのでバージョン番号に意味が無い。
            version = "0.0.0";
            # ドキュメントやデータの変更でF#の再ビルドが走らないようにソースを限定する。
            src = lib.fileset.toSource {
              root = ./.;
              fileset = lib.fileset.unions [
                # アナライザーの参照はDirectory.Build.propsで全プロジェクトへ注入しているため、
                # restoreの整合性のためにソースへ含める。
                ./Directory.Build.props
                ./Directory.Build.targets
                # リント対象のプロジェクトをglobで集約する単一エントリポイント。
                ./lint.proj
                ./src
                ./test
              ];
            };
            # BluePromptRfc.Analyzersはリント専用の自作アナライザーで配布物ではないが、
            # NuGet依存をdeps.jsonへ含めてサンドボックス内でビルドできるようにするため、
            # projectFileの一覧に含める。
            projectFile = [
              "src/BluePromptRfc/BluePromptRfc.fsproj"
              "src/BluePromptRfc.Analyzers/BluePromptRfc.Analyzers.fsproj"
            ];
            testProjectFile = "test/BluePromptRfc.Test/BluePromptRfc.Test.fsproj";
            nugetDeps = ./deps.json;
            dotnet-sdk = pkgs.dotnet-sdk_10;
            dotnet-runtime = pkgs.dotnetCorePackages.runtime_10_0;
            doCheck = true;
            nativeCheckInputs = [
              fsharp-analyzers
            ];
            # F#アナライザーによるリントもテストに続けて実行する。
            # nix-fast-buildの統合チェックにリンターを含めるため。
            # -warnaserrorで警告も失敗へ昇格して違反を検出する。
            # Configurationにはビルドと同じ構成(既定はRelease)を指定し、
            # Directory.Build.targetsがCLIのconfigurationフラグへ引き渡すことで、
            # 解析対象を実際にテストされる構成へ揃える。
            # buildPhaseの出力はRuntimeIdentifier付きの別パスへ出るため再利用はされず、
            # 自作アナライザーのRID無しビルドが1回走る。
            # 並列数はnixpkgsのdotnetフック群と同じくNixが割り当てたコア数へ揃えて、
            # 複数derivationの並行ビルド時のCPUの過剰割り当てを避ける。
            # 復元はconfigurePhaseがRuntimeIdentifier付きで済ませているため、
            # リントの入口の復元は飛ばしてinstallPhaseが使う結果を上書きしないようにする。
            postCheck = ''
              dotnet msbuild lint.proj /t:AnalyzeFSharpProject -warnaserror \
                -maxcpucount:"$NIX_BUILD_CORES" -p:Configuration="$dotnetBuildType" \
                -p:BluePromptRfcLintRestore=false
            '';
            executables = [ "BluePromptRfc" ];
            meta = {
              description = "Collect and analyze appearance attributes of Blue Archive characters";
              mainProgram = "BluePromptRfc";
            };
          };

          # NuGet依存のロックファイルの再生成と整形を一回の実行で済ませる。
          # FSharp.Coreの固定版とF#アナライザーのCLIのhashのように、
          # SDKの版から決まるのにRenovateが追従しないものもここで揃える。
          # コミットは他の変更とコミット単位を揃えたいため行わない。
          # fetch-depsはネットワークを使うためNixサンドボックス外で実行する必要があり、
          # nix runで起動するスクリプトとして提供する。
          update-deps = pkgs.writeShellApplication {
            name = "update-deps";
            runtimeInputs = [
              pkgs.curl
              pkgs.git
              pkgs.gnused
              pkgs.jq
              pkgs.nix
              pkgs.xmlstarlet
            ];
            text = ''
              cd "$(git rev-parse --show-toplevel)"
              # FSharp.CoreはFSharp.Analyzers.SDKが完全一致で要求する版へ固定する必要があり、
              # 食い違っていると復元自体が失敗するため、fetch-depsより先に揃える。
              # RenovateはSDKしか上げないので、SDKのnuspecから要求する版を読み取る。
              sdk_version=$(
                xmlstarlet select --template \
                  --value-of '//PackageReference[@Include="FSharp.Analyzers.SDK"]/@Version' \
                  src/BluePromptRfc.Analyzers/BluePromptRfc.Analyzers.fsproj
              )
              fsharp_core_version=$(
                curl --fail --silent --show-error --location \
                  "https://api.nuget.org/v3-flatcontainer/fsharp.analyzers.sdk/$sdk_version/fsharp.analyzers.sdk.nuspec" |
                  xmlstarlet select -N nuspec=http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd \
                    --template --match '//nuspec:dependency[@id="FSharp.Core"]' --value-of @version --nl |
                  sort --unique |
                  tr --delete '[]'
              )
              if [[ ! $fsharp_core_version =~ ^[0-9.]+$ ]]; then
                echo "FSharp.Analyzers.SDK $sdk_version が要求するFSharp.Coreの版を1つに決められません: $fsharp_core_version" >&2
                exit 1
              fi
              sed --in-place \
                "s|<FSharpCoreVersion>[^<]*</FSharpCoreVersion>|<FSharpCoreVersion>$fsharp_core_version</FSharpCoreVersion>|" \
                Directory.Build.props
              # fetch-depsは評価時点のソースを復元するため、
              # 上で書き換えた内容を反映させるにはここで評価し直す必要がある。
              "$(nix build --no-link --print-out-paths .#blue-prompt-rfc.fetch-deps)" deps.json
              # CLIツールのパッケージはfetch-depsの対象にならないため、
              # SDKと同じ版のhashを別に取得してflake.nixが読むファイルへ書き出す。
              version=$(jq --raw-output '.[] | select(.pname == "FSharp.Analyzers.SDK") | .version' deps.json)
              hash=$(
                nix store prefetch-file --json --hash-type sha256 \
                  "https://www.nuget.org/api/v2/package/fsharp-analyzers/$version" |
                  jq --raw-output .hash
              )
              jq --null-input --arg version "$version" --arg hash "$hash" \
                '{ version: $version, hash: $hash }' >fsharp-analyzers.json
              # 生成されたJSONをリポジトリのフォーマット規約(prettier)に揃える。
              nix fmt deps.json fsharp-analyzers.json
            '';
          };

          # `data/`の加工したデータは`blue-prompt-rfc build`の生成物で、
          # 変換の処理を直したのに生成し直すのを忘れたままコミットしても気付けない。
          # コミット済みの入力から生成し直して、コミット済みの出力と差分が出ないことを確かめる。
          # ネットワークから取得したデータは入力としてそのまま使い、ここでは取得し直さない。
          data-generated =
            let
              # buildは書き出した直後にnix fmtを起動する。
              # サンドボックスにはnixもflakeも無いが、
              # 整形を挟まないとコミット済みのデータと形が揃わないため、
              # 同じ設定のtreefmtへ橋渡しするnixを置く。
              #
              # 引数はfmtと--とパスの並びで渡ってくる前提を置いている。
              # Fmt側が--を落としたりオプションを足したりすると、
              # 黙ってパスを1つ食い潰したまま別のものを整形して、
              # このチェックが誤った理由で通ったり落ちたりするため、
              # 前提が崩れたらその場で止める。
              nixShim = pkgs.writeShellScriptBin "nix" ''
                if [ "$1" != fmt ] || [ "$2" != -- ]; then
                  echo "想定していないnixの呼び出しです: $*" >&2
                  exit 1
                fi
                shift 2
                exec ${lib.getExe config.treefmt.build.wrapper} "$@"
              '';
            in
            pkgs.runCommand "data-generated"
              {
                nativeBuildInputs = [
                  nixShim
                  pkgs.diffutils
                ];
              }
              ''
                # dotnetランタイムがユーザプロファイルへ書き込もうとするため、
                # サンドボックス内でも書けるHOMEを用意する。
                export HOME="$TMPDIR"
                mkdir -p work
                # treefmtはflake.nixを目印に木の根を探し、
                # そこからprettierが行の長さなどの設定を読む。
                touch work/flake.nix
                cp ${./.editorconfig} work/.editorconfig
                cp ${./.editorconfig-checker.json} work/.editorconfig-checker.json
                cp ${./00-attributes.md} work/00-attributes.md
                cp ${./03-appearance-template.md} work/03-appearance-template.md
                cp -r ${./data} work/data
                chmod -R u+w work
                ${lib.getExe blue-prompt-rfc} build --root work
                if ! diff -ru ${./data} work/data; then
                  echo "dataが生成し直されていません。blue-prompt-rfc buildを実行してください" >&2
                  exit 1
                fi
                touch $out
              '';

          # 記入結果のJSONが、一緒に生成したJSON Schemaに合っていることを確かめる。
          # JSON Schemaもメタスキーマに照らして、スキーマとして正しい形かを確かめる。
          # JSON Schemaはテンプレートの文書から作るので、
          # 生成の処理とスキーマの作り方が食い違うとここで分かる。
          appearance-sheets-schema =
            pkgs.runCommand "appearance-sheets-schema"
              {
                nativeBuildInputs = [
                  pkgs.check-jsonschema
                  pkgs.findutils
                ];
              }
              ''
                # check-jsonschemaはキャッシュをユーザのディレクトリへ書こうとするため、
                # サンドボックス内でも書けるHOMEを用意する。
                export HOME="$TMPDIR"
                cd ${./data/appearance_sheets}
                check-jsonschema --check-metaschema schema.json
                # スキーマ自体を除いた、キャラクターごとのディレクトリの中のJSONだけを検査する。
                find . -mindepth 2 -name '*.json' -print0 |
                  xargs -0 check-jsonschema --schemafile schema.json
                touch $out
              '';

          # コマンドを手元のソースからReleaseで起動する。
          # dotnet runは構成を指定しないとDebugでビルドするが、
          # MSBuildにはdotnet runからの呼び出しを見分ける手掛かりが無く、
          # 既定の構成を変えるとdotnet buildやdotnet testやリントまでReleaseになってしまう。
          # 開発時の解析はDebugのままにして、実行だけを速くするためにコマンドを分ける。
          # dotnet runは呼び出し元のディレクトリで起動するので、
          # リポジトリのルートの探索はこのコマンドを呼んだ場所が起点になる。
          blue-prompt-rfc-dev = pkgs.writeShellApplication {
            name = "blue-prompt-rfc";
            runtimeInputs = [ pkgs.git ];
            # コマンド置換を引数へ直接書くとset -eが効かないため、
            # リポジトリの外で呼ばれた時にその場で止まるよう変数へ受ける。
            text = ''
              root=$(git rev-parse --show-toplevel)
              exec dotnet run --configuration Release --project "$root/src/BluePromptRfc" -- "$@"
            '';
          };
        in
        {
          treefmt.config = {
            projectRootFile = "flake.nix";
            programs = {
              actionlint.enable = true;
              deadnix.enable = true;
              fantomas = {
                enable = true;
                # デフォルトはpkgs.dotnet-sdk(SDK 8)なのでプロジェクトと同じSDK 10に揃える。
                dotnet-sdk = pkgs.dotnet-sdk_10;
              };
              nixf-diagnose.enable = true;
              nixfmt.enable = true;
              prettier.enable = true;
              shellcheck.enable = true;
              shfmt.enable = true;
              statix.enable = true;
              zizmor.enable = true;
            };
            settings.formatter = {
              editorconfig-checker = {
                command = pkgs.editorconfig-checker;
                includes = [ "*" ];
                # 他のフォーマッタが整形した後の結果を検査します。
                priority = 1;
              };
              # 取得した一次資料はダウンロードしたままの状態で保存します。
              prettier.excludes = [ "data/raw/*" ];
              zizmor.options = [ "--pedantic" ];
            };
          };

          # CIはnix-fast-buildを既定のchecksに対して実行するため、
          # パッケージのビルドもchecksへ露出させて検証対象に含める。
          # テストとリントはパッケージのビルドの中で走る。
          checks = {
            package-blue-prompt-rfc = blue-prompt-rfc;
            inherit appearance-sheets-schema data-generated;
          };

          packages = {
            default = blue-prompt-rfc;
            # flake.lockの管理バージョンをre-exportすることで安定した利用を促進。
            inherit (pkgs)
              nix-fast-build
              ;

            inherit
              blue-prompt-rfc
              update-deps
              ;
          };

          devShells.default = pkgs.mkShell {
            buildInputs = with pkgs; [
              # treefmtで指定したプログラムの単体版。
              actionlint
              deadnix
              editorconfig-checker
              fantomas
              nixf-diagnose
              nixfmt
              prettier
              shellcheck
              shfmt
              statix
              typos
              zizmor

              # nixの関連ツール。
              nix-fast-build

              # GitHub関連ツール。
              gh

              # F#開発ツール。
              dotnet-sdk_10
              fsautocomplete
              fsharp-analyzers
              blue-prompt-rfc-dev
            ];
            env = {
              DOTNET_ROOT = "${pkgs.dotnet-sdk_10}/share/dotnet";
              # 初回実行時のウェルカムバナーやロゴ出力を抑止してコマンド出力を綺麗に保つ。
              DOTNET_NOLOGO = "1";
            };
          };
        };
    };

  nixConfig = {
    extra-substituters = [
      "https://cache.nixos.org/"
      "https://nix-community.cachix.org/"
      "https://ncaq.cachix.org/"
      "https://niks3-public.ncaq.net/"
    ];
    extra-trusted-public-keys = [
      "cache.nixos.org-1:6NCHdD59X431o0gWypbMrAURkbJ16ZPMQFGspcDShjY="
      "nix-community.cachix.org-1:mB9FSh9qf2dCimDSUo8Zy7bkq5CX+/rkCWyvRCYg3Fs="
      "ncaq.cachix.org-1:XF346GXI2n77SB5Yzqwhdfo7r0nFcZBaHsiiMOEljiE="
      "niks3-public.ncaq.net-1:e/B9GomqDchMBmx3IW/TMQDF8sjUCQzEofKhpehXl04="
    ];
  };
}

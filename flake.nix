{
  inputs = {
    nixpkgs.url = "github:NixOS/nixpkgs/nixos-26.05";
    flake-parts.url = "github:hercules-ci/flake-parts";
    treefmt-nix = {
      url = "github:numtide/treefmt-nix";
      inputs.nixpkgs.follows = "nixpkgs";
    };
    pyproject-nix = {
      url = "github:pyproject-nix/pyproject.nix";
      inputs.nixpkgs.follows = "nixpkgs";
    };
    uv2nix = {
      url = "github:pyproject-nix/uv2nix";
      inputs = {
        nixpkgs.follows = "nixpkgs";
        pyproject-nix.follows = "pyproject-nix";
      };
    };
    pyproject-build-systems = {
      url = "github:pyproject-nix/build-system-pkgs";
      inputs = {
        nixpkgs.follows = "nixpkgs";
        pyproject-nix.follows = "pyproject-nix";
        uv2nix.follows = "uv2nix";
      };
    };
  };

  outputs =
    inputs@{
      flake-parts,
      treefmt-nix,
      pyproject-nix,
      uv2nix,
      pyproject-build-systems,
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
          pkgs,
          lib,
          ...
        }:
        let
          python = pkgs.python313;

          # Pythonパッケージのビルドに必要なファイルだけを含めて、
          # ドキュメントやデータの変更で再ビルドされないようにします。
          workspaceSrc = lib.fileset.toSource {
            root = ./.;
            fileset = lib.fileset.unions [
              ./README.md
              ./pyproject.toml
              ./src
              ./uv.lock
            ];
          };
          # テストは実データを使った回帰テストも含むので、データと属性文書も含めます。
          testSrc = lib.fileset.toSource {
            root = ./.;
            fileset = lib.fileset.unions [
              ./00-attributes.md
              ./data
              ./pyproject.toml
              ./src
              ./tests
            ];
          };

          workspace = uv2nix.lib.workspace.loadWorkspace { workspaceRoot = ./.; };
          pythonSet = (pkgs.callPackage pyproject-nix.build.packages { inherit python; }).overrideScope (
            lib.composeManyExtensions [
              pyproject-build-systems.overlays.wheel
              (workspace.mkPyprojectOverlay { sourcePreference = "wheel"; })
              (_final: prev: {
                blue-prompt-rfc = prev.blue-prompt-rfc.overrideAttrs { src = workspaceSrc; };
              })
            ]
          );
          # 実行用の環境と、テストなどの開発用依存を含む環境です。
          venv = pythonSet.mkVirtualEnv "blue-prompt-rfc-env" workspace.deps.default;
          devVenv = pythonSet.mkVirtualEnv "blue-prompt-rfc-dev-env" workspace.deps.all;
          # 開発シェルではソースの変更がすぐ反映されるeditableインストールにします。
          editableVenv =
            (pythonSet.overrideScope (workspace.mkEditablePyprojectOverlay { root = "$REPO_ROOT"; }))
            .mkVirtualEnv
              "blue-prompt-rfc-editable-env"
              workspace.deps.all;
        in
        {
          treefmt.config = {
            projectRootFile = "flake.nix";
            programs = {
              actionlint.enable = true;
              deadnix.enable = true;
              nixf-diagnose.enable = true;
              nixfmt.enable = true;
              prettier.enable = true;
              ruff-check.enable = true;
              ruff-format.enable = true;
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

          checks = {
            pyright =
              pkgs.runCommand "pyright"
                {
                  nativeBuildInputs = [ pkgs.pyright ];
                }
                ''
                  export HOME="$TMPDIR"
                  cd ${testSrc}
                  pyright --pythonpath ${devVenv}/bin/python
                  touch "$out"
                '';
            pytest =
              pkgs.runCommand "pytest"
                {
                  nativeBuildInputs = [ devVenv ];
                }
                ''
                  cd ${testSrc}
                  pytest -p no:cacheprovider
                  touch "$out"
                '';
          };

          packages = {
            default = venv;
            # flake.lockの管理バージョンをre-exportすることで安定した利用を促進。
            inherit (pkgs)
              nix-fast-build
              ;
          };

          apps.default = {
            type = "app";
            program = "${venv}/bin/blue-prompt-rfc";
            meta.description = "Collect and analyze appearance attributes of Blue Archive characters";
          };

          devShells.default = pkgs.mkShell {
            buildInputs = with pkgs; [
              # treefmtで指定したプログラムの単体版。
              actionlint
              deadnix
              editorconfig-checker
              nixf-diagnose
              nixfmt
              prettier
              ruff
              shellcheck
              shfmt
              statix
              typos
              zizmor

              # Python関連ツール。
              editableVenv
              pyright
              uv

              # nixの関連ツール。
              nix-fast-build

              # GitHub関連ツール。
              gh
            ];
            env = {
              # 仮想環境はuv2nixで用意するので、uvには同期させずそれを使わせます。
              UV_NO_SYNC = "1";
              UV_PYTHON = "${editableVenv}/bin/python";
              UV_PYTHON_DOWNLOADS = "never";
            };
            shellHook = ''
              unset PYTHONPATH
              REPO_ROOT="$(git rev-parse --show-toplevel)"
              export REPO_ROOT
            '';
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

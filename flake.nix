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
          pkgs,
          lib,
          ...
        }:
        let
          python = pkgs.python313;
          # Pythonの検査に必要なファイルだけを含めて、
          # ドキュメントやデータの変更で検査が再実行されないようにします。
          pythonSrc = lib.fileset.toSource {
            root = ./.;
            fileset = lib.fileset.unions [
              ./pyproject.toml
              (lib.fileset.fileFilter (file: file.hasExt "py") ./scripts)
            ];
          };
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
              zizmor.options = [ "--pedantic" ];
            };
          };

          checks = {
            pyright =
              pkgs.runCommand "pyright"
                {
                  nativeBuildInputs = [
                    pkgs.pyright
                    python
                  ];
                }
                ''
                  export HOME="$TMPDIR"
                  cd ${pythonSrc}
                  pyright --pythonpath ${lib.getExe python}
                  touch "$out"
                '';
          };

          packages = {
            # flake.lockの管理バージョンをre-exportすることで安定した利用を促進。
            inherit (pkgs)
              nix-fast-build
              ;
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
              pyright
              python
              uv

              # nixの関連ツール。
              nix-fast-build

              # GitHub関連ツール。
              gh
            ];
            env = {
              # uvにはNixで用意したPythonを使わせます。
              UV_PYTHON = lib.getExe python;
              UV_PYTHON_DOWNLOADS = "never";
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

#!/usr/bin/env bash
#
# uninstall.sh — Remove a user-scoped searchub installation.
#
# Usage:
#   ./uninstall.sh               # default user-scoped install directory
#   ./uninstall.sh --dir ~/bin   # custom install directory
#
# The script removes only installer-managed CLI files. It does not modify
# credential configuration via XAI_API_KEY, .env files, or auth-managed storage.
#

set -euo pipefail

INSTALL_DIR=""

detect_shell() {
    local shell_name=""

    if command -v ps >/dev/null 2>&1; then
        shell_name="$(ps -p "$PPID" -o comm= 2>/dev/null || true)"
        shell_name="${shell_name##*/}"
    fi

    if [[ -z "$shell_name" && -n "${SHELL:-}" ]]; then
        shell_name="${SHELL##*/}"
    fi

    case "${shell_name}" in
        bash|zsh|fish) echo "$shell_name"; return 0 ;;
        sh|dash|ksh)   echo "bash";      return 0 ;;
        *)             echo "bash";      return 0 ;;
    esac
}

get_profile_path() {
    local shell_name="$1"
    case "$shell_name" in
        bash) echo "${HOME}/.bashrc" ;;
        zsh)  echo "${HOME}/.zshrc" ;;
        fish)
            mkdir -p "${HOME}/.config/fish"
            echo "${HOME}/.config/fish/config.fish"
            ;;
    esac
}

backup_profile() {
    local profile_path="$1"
    local backup_path="${profile_path}.searchub-backup-$(date +%Y%m%d%H%M%S)"

    if [[ -f "$profile_path" ]]; then
        cp "$profile_path" "$backup_path"
        echo "Backup created: ${backup_path}"
    fi
}

remove_from_path() {
    local install_dir="$1"
    local shell_name
    local profile_path

    shell_name="$(detect_shell)"
    profile_path="$(get_profile_path "$shell_name")"

    if [[ -f "$profile_path" ]] && grep -q "^# searchub PATH begin" "$profile_path" 2>/dev/null; then
        backup_profile "$profile_path"

        if [[ "$(uname -s)" == "Darwin" ]]; then
            sed -i '' '/^# searchub PATH begin/,/^# searchub PATH end/d' "$profile_path"
        else
            sed -i '/^# searchub PATH begin/,/^# searchub PATH end/d' "$profile_path"
        fi

        if command -v perl >/dev/null 2>&1; then
            perl -i -0 -pe 's/\n{3,}/\n\n/g' "$profile_path" 2>/dev/null || true
        fi

        echo "Removed searchub PATH entry from ${profile_path}."
    fi

    case ":${PATH}:" in
        *":${install_dir}:"*)
            echo "NOTE: The install directory may still be present in your PATH or shell profile."
            ;;
        *)
            echo "No current PATH entry was detected for the install directory."
            ;;
    esac
}

while [[ $# -gt 0 ]]; do
    case "$1" in
        --dir)
            INSTALL_DIR="$2"
            shift 2
            ;;
        --help|-h)
            echo "Usage: $0 [--dir <path>]"
            echo ""
            echo "  --dir <path>      Installation directory."
            echo "                    Default: \$HOME/.searchub/bin"
            exit 0
            ;;
        *)
            echo "error: unknown argument '$1'" >&2
            echo "Usage: $0 [--dir <path>]" >&2
            exit 1
            ;;
    esac
done

if [[ -z "$INSTALL_DIR" ]]; then
    INSTALL_DIR="${HOME}/.searchub/bin"
fi

MANAGED_PATHS=(
    "${INSTALL_DIR}/searchub"
)

REMOVED_PATHS=()
REMOVED_DIRECTORY=0

echo "=== searchub Uninstaller ==="
echo ""
echo "Install target: ${INSTALL_DIR}"

if [[ -d "$INSTALL_DIR" ]]; then
    for managed_path in "${MANAGED_PATHS[@]}"; do
        if [[ -f "$managed_path" ]]; then
            rm -f "$managed_path"
            REMOVED_PATHS+=("$managed_path")
        fi
    done

    if [[ -z "$(find "$INSTALL_DIR" -mindepth 1 -maxdepth 1 -print -quit)" ]]; then
        rmdir "$INSTALL_DIR"
        REMOVED_DIRECTORY=1
    fi
fi

echo ""
if [[ ${#REMOVED_PATHS[@]} -gt 0 ]]; then
    echo "Removed managed searchub files:"
    for removed_path in "${REMOVED_PATHS[@]}"; do
        echo "  ${removed_path}"
    done
else
    echo "No managed searchub files were present to remove."
fi

if [[ $REMOVED_DIRECTORY -eq 1 ]]; then
    echo "Removed empty install directory: ${INSTALL_DIR}"
elif [[ -d "$INSTALL_DIR" ]]; then
    echo "Install directory left in place because it still contains non-managed files."
fi

echo ""
remove_from_path "$INSTALL_DIR"
echo "Credential configuration via XAI_API_KEY, .env files, or auth-managed storage was not modified."
echo ""
echo "Uninstall complete!"
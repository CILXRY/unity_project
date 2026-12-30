#!/bin/sh
# ============================================================
# UnityYAMLMerge 的 git 合并驱动包装脚本（自适应版）
#
# 由 .git/config 注册（每个 clone 执行一次 Tools/git/setup-merge-driver.sh）：
#   merge.unityyamlmerge.driver = sh "<仓库>/Tools/git/unityyamlmerge.sh" %O %B %A %P
#
# 工具路径查找顺序（无需硬编码路径）：
#   1. 环境变量 UNITY_YAMLMERGE   直接指向 UnityYAMLMerge 可执行文件
#   2. 环境变量 UNITY_EDITOR_PATH 指向 Unity 编辑器目录（.../Editor 或 Unity.app）
#   3. 自动探测：按 ProjectSettings/ProjectVersion.txt 里的版本号，
#      在 Unity Hub 默认目录和独立安装默认目录中查找（Windows / macOS / Linux）
#   都找不到时给出明确提示并返回非 0，该文件退回手动解决，不影响其他文件。
#
# 为什么需要包装：
#   git 调用合并驱动时传入的是无扩展名的临时文件（.merge_file_XXXXXX），
#   而 UnityYAMLMerge 依赖扩展名（.unity/.prefab）选择处理策略，
#   直接调用会报 "Couldn't locate merge tool to handle extension merge_file_..." 并失败。
#   本脚本先把三个输入复制成带仓库原扩展名的副本，再调用工具，
#   合并结果写回 git 的本地临时文件（$OURS），返回码原样传给 git。
# ============================================================

BASE="$1"      # %O 共同祖先
THEIRS="$2"    # %B 对方版本
OURS="$3"      # %A 本地版本（合并结果写回这个文件）
shift 3
REPO_PATH="$*" # %P 仓库内文件路径（用于取扩展名）

ROOT=$(git rev-parse --show-toplevel 2>/dev/null) || ROOT="."

# 仓库当前使用的 Unity 版本
VERSION=$(sed -n 's/^m_EditorVersion: *//p' "$ROOT/ProjectSettings/ProjectVersion.txt" 2>/dev/null | tr -d '\r')

# 返回候选路径中第一个存在的文件
first_existing() {
  for p in "$@"; do
    if [ -n "$p" ] && [ -f "$p" ]; then
      printf '%s\n' "$p"
      return 0
    fi
  done
  return 1
}

find_tool() {
  # 1. 直接指定工具可执行文件
  if [ -n "$UNITY_YAMLMERGE" ]; then
    if [ -f "$UNITY_YAMLMERGE" ]; then
      printf '%s\n' "$UNITY_YAMLMERGE"
      return 0
    fi
    echo "unityyamlmerge: 环境变量 UNITY_YAMLMERGE 指向的文件不存在: $UNITY_YAMLMERGE" >&2
    return 1
  fi

  # 2. 指定编辑器目录
  if [ -n "$UNITY_EDITOR_PATH" ]; then
    if first_existing \
      "$UNITY_EDITOR_PATH/Data/Tools/UnityYAMLMerge.exe" \
      "$UNITY_EDITOR_PATH/Data/Tools/UnityYAMLMerge" \
      "$UNITY_EDITOR_PATH/Contents/Tools/UnityYAMLMerge" \
      "$UNITY_EDITOR_PATH"; then
      return 0
    fi
    echo "unityyamlmerge: 环境变量 UNITY_EDITOR_PATH 下找不到 UnityYAMLMerge: $UNITY_EDITOR_PATH" >&2
    return 1
  fi

  # 3. 按系统自动探测
  case "$(uname -s)" in
    MINGW* | MSYS* | CYGWIN*)
      # Windows：Hub 默认目录 + 独立安装包默认目录（Unity <版本>） + 兜底扫描
      PF="${ProgramFiles:-${PROGRAMFILES:-C:/Program Files}}"
      if command -v cygpath >/dev/null 2>&1; then
        PF=$(cygpath -u "$PF")
      fi
      first_existing \
        "$PF/Unity/Hub/Editor/$VERSION/Editor/Data/Tools/UnityYAMLMerge.exe" \
        "$PF/Unity $VERSION/Editor/Data/Tools/UnityYAMLMerge.exe" \
        "$PF/Unity/Editor/Data/Tools/UnityYAMLMerge.exe" \
        "$PF"/Unity*/Editor/Data/Tools/UnityYAMLMerge.exe \
        "$PF"/Unity/Hub/Editor/*/Editor/Data/Tools/UnityYAMLMerge.exe
      ;;
    Darwin)
      # macOS：Hub 默认目录 + 独立安装默认目录
      first_existing \
        "/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/Tools/UnityYAMLMerge" \
        "$HOME/Unity/Hub/Editor/$VERSION/Unity.app/Contents/Tools/UnityYAMLMerge" \
        "/Applications/Unity/Unity.app/Contents/Tools/UnityYAMLMerge"
      ;;
    *)
      # Linux：Hub 默认目录 + 常见安装目录
      first_existing \
        "$HOME/Unity/Hub/Editor/$VERSION/Editor/Data/Tools/UnityYAMLMerge" \
        "/opt/unity/Editor/Data/Tools/UnityYAMLMerge" \
        "/opt/Unity/Editor/Data/Tools/UnityYAMLMerge"
      ;;
  esac
}

TOOL=$(find_tool)
if [ -z "$TOOL" ]; then
  # 环境变量覆盖出错时 find_tool 已给出具体原因，这里只为"完全没找到"补充指引
  if [ -z "$UNITY_YAMLMERGE" ] && [ -z "$UNITY_EDITOR_PATH" ]; then
    echo "unityyamlmerge: 找不到 UnityYAMLMerge 可执行文件（仓库 Unity 版本: ${VERSION:-未知}）。" >&2
    echo "  请设置环境变量 UNITY_YAMLMERGE（直接指向工具）或 UNITY_EDITOR_PATH（Unity 编辑器目录）。" >&2
  fi
  exit 1
fi

# 取仓库文件的扩展名；无扩展名时按 unity 场景处理
case "$REPO_PATH" in
  *.*) EXT="${REPO_PATH##*.}" ;;
  *) EXT="unity" ;;
esac

TMPD="$ROOT/.git/smartmerge.$$"
mkdir -p "$TMPD" || exit 1
trap 'rm -rf "$TMPD"' EXIT INT TERM

cp "$BASE"   "$TMPD/base.$EXT"   || exit 1
cp "$THEIRS" "$TMPD/theirs.$EXT" || exit 1
cp "$OURS"   "$TMPD/ours.$EXT"   || exit 1

# 用法: merge -p <base> <left(对方)> <right(本地)> <dest(写回 git 本地文件)>
# 工具自身的 stdout/stderr 提示会污染 git 输出，这里屏蔽；失败时由脚本给出明确提示
"$TOOL" merge -p \
  "$TMPD/base.$EXT" "$TMPD/theirs.$EXT" "$TMPD/ours.$EXT" "$OURS" >/dev/null 2>&1
RC=$?
if [ "$RC" -ne 0 ]; then
  echo "unityyamlmerge: 无法自动合并 $REPO_PATH（同一字段两边都改了），已保留本地版本，请手动解决冲突" >&2
fi
exit $RC

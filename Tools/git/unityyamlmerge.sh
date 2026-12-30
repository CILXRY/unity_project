#!/bin/sh
# ============================================================
# UnityYAMLMerge 的 git 合并驱动包装脚本
#
# 为什么需要它：
#   git 调用合并驱动时传入的是无扩展名的临时文件（.merge_file_XXXXXX），
#   而 UnityYAMLMerge 依赖扩展名（.unity/.prefab）选择处理策略，
#   直接调用会报 "Couldn't locate merge tool to handle extension merge_file_..." 并失败。
#   本脚本先把三个输入复制成带仓库原扩展名的副本，再调用工具，
#   合并结果写回 git 的本地临时文件（$OURS），返回码原样传给 git。
#
# 由 .git/config 中的 merge.unityyamlmerge.driver 调用：
#   sh Tools/git/unityyamlmerge.sh "<UnityYAMLMerge.exe 绝对路径>" %O %B %A %P
# ============================================================

UNITY_MERGE_TOOL="$1" # UnityYAMLMerge.exe 路径
BASE="$2"             # %O 共同祖先
THEIRS="$3"           # %B 对方版本
OURS="$4"             # %A 本地版本（合并结果写回这个文件）
shift 4
REPO_PATH="$*"        # %P 仓库内文件路径（用于取扩展名）

if [ ! -f "$UNITY_MERGE_TOOL" ]; then
  echo "unityyamlmerge: 找不到 $UNITY_MERGE_TOOL" >&2
  exit 1
fi

# 取仓库文件的扩展名；无扩展名时退回 unity（Unity YAML 按场景处理）
case "$REPO_PATH" in
  *.*) EXT="${REPO_PATH##*.}" ;;
  *)   EXT="unity" ;;
esac

ROOT=$(git rev-parse --show-toplevel 2>/dev/null) || ROOT="."
TMPD="$ROOT/.git/smartmerge.$$"
mkdir -p "$TMPD" || exit 1
trap 'rm -rf "$TMPD"' EXIT INT TERM

cp "$BASE"   "$TMPD/base.$EXT"   || exit 1
cp "$THEIRS" "$TMPD/theirs.$EXT" || exit 1
cp "$OURS"   "$TMPD/ours.$EXT"   || exit 1

# 用法: merge -p <base> <left(对方)> <right(本地)> <dest(写回 git 本地文件)>
# 工具自身的 stdout/stderr 提示会污染 git 输出，这里屏蔽；失败时由脚本给出明确提示
"$UNITY_MERGE_TOOL" merge -p \
  "$TMPD/base.$EXT" "$TMPD/theirs.$EXT" "$TMPD/ours.$EXT" "$OURS" >/dev/null 2>&1
RC=$?
if [ "$RC" -ne 0 ]; then
  echo "unityyamlmerge: 无法自动合并 $REPO_PATH（同一字段两边都改了），已保留本地版本，请手动解决冲突" >&2
fi
exit $RC

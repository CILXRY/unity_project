#!/bin/sh
# ============================================================
# 在当前仓库注册 UnityYAMLMerge 合并驱动（每个 clone 只需执行一次）
#   用法:  sh Tools/git/setup-merge-driver.sh
#
# 这个配置保存在 .git/config（本机本地），不会随仓库同步；
# 编辑器路径不需要填写，合并时会自动探测。
# 如需覆盖：设置环境变量 UNITY_EDITOR_PATH 或 UNITY_YAMLMERGE 后重新合并即可。
# ============================================================
set -e

ROOT=$(git rev-parse --show-toplevel 2>/dev/null) || {
  echo "setup-merge-driver: 请在 git 仓库目录内运行" >&2
  exit 1
}
cd "$ROOT"

git config --local merge.unityyamlmerge.name "Unity SmartMerge"
git config --local merge.unityyamlmerge.driver 'sh "$(git rev-parse --show-toplevel)/Tools/git/unityyamlmerge.sh" %O %B %A %P'
git config --local merge.unityyamlmerge.recursive binary

echo "已注册 UnityYAMLMerge 合并驱动: merge.unityyamlmerge"
echo "作用范围: *.unity *.prefab *.asset *.mat *.controller *.anim *.meta 的合并冲突"
echo "编辑器路径: 自动探测；可用环境变量 UNITY_EDITOR_PATH 或 UNITY_YAMLMERGE 覆盖"

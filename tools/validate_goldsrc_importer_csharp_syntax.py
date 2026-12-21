#!/usr/bin/env python3
"""Parse the GoldSrc import/runtime C# sources with tree-sitter (syntax only, not Unity compilation)."""
from __future__ import annotations
import argparse
from pathlib import Path
from tree_sitter import Language, Parser
import tree_sitter_c_sharp

FILES = [
    "Assets/_Project/Editor/CSMClassicPlayerModelImporter.cs",
    "Assets/_Project/Editor/CSMGoldSrcViewModelImporter.cs",
    "Assets/_Project/Editor/CSMModcsWeaponViewModelImportMenu.cs",
    "Assets/_Project/Scripts/Player/CSMGoldSrcPlayerModelData.cs",
    "Assets/_Project/Scripts/Player/CSMGoldSrcPlayerModelInstance.cs",
    "Assets/_Project/Scripts/Player/CSMGoldSrcPlayerAnimationDriver.cs",
    "Assets/_Project/Scripts/Player/CSMGoldSrcSequenceEventBehaviour.cs",
    "Assets/_Project/Scripts/Player/CSMGoldSrcBoneController.cs",
    "Assets/_Project/Scripts/Player/CSMPlayerModelPresenter.cs",
    "Assets/_Project/Editor/CSMDust2LocalPlayerBuilder.cs",
    "Assets/_Project/Scripts/Player/CSMPlayerModelLifecycle.cs",
    "Assets/_Project/Scripts/Combat/CSMGoldSrcWeaponViewModelData.cs",
    "Assets/_Project/Scripts/Combat/CSMGoldSrcViewModelAnimator.cs",
    "Assets/_Project/Scripts/Combat/CSMWeaponViewModel.cs",
    "Assets/_Project/Scripts/Combat/CSMWeaponDefinition.cs",
    "Assets/_Project/Scripts/Combat/CSMHitbox.cs",
    "Assets/_Project/Scripts/Combat/CSMHealthArmor.cs",
    "Assets/_Project/Scripts/Presentation/CSMClassicHudSpriteLibrary.cs",
    "Assets/_Project/Editor/CSMClassicHudSpriteImporter.cs",
    "Assets/_Project/Editor/CSMClassicHudInstaller.cs",
    "Assets/_Project/Editor/CSMCloudUnityValidation.cs",
    "Assets/_Project/Scripts/Presentation/CSMClassicHud.cs",
]

def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", type=Path, default=Path("."))
    args = parser.parse_args()
    csharp = Language(tree_sitter_c_sharp.language())
    syntax_parser = Parser(csharp)
    failures = []
    for relative in FILES:
        path = args.root / relative
        if not path.is_file():
            failures.append(f"Missing source: {relative}")
            continue
        tree = syntax_parser.parse(path.read_bytes())
        if tree.root_node.has_error:
            stack = [tree.root_node]
            errors = []
            while stack:
                node = stack.pop()
                if node.type == "ERROR" or node.is_missing:
                    errors.append(f"{node.type} at {node.start_point}..{node.end_point}")
                stack.extend(reversed(node.children))
            failures.append(f"{relative}: " + "; ".join(errors[:12]))
    if failures:
        for failure in failures: print(failure)
        return 1
    print(f"C# syntax parsed successfully: {len(FILES)} source files. This is not Unity Editor compilation.")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())

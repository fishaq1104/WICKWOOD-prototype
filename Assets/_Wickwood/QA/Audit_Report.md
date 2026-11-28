# Wickwood scene audit
Generated 2026-11-20 22:13. Re-run any time: Wickwood > Phase 6 > Audit All Scenes.

**Must fix:** 0  |  **Should fix:** 1  |  **Info:** 5

## Scene budgets
| Scene | Meshes | Triangles (full detail) | Materials | Point/spot lights | Particle systems |
|---|---|---|---|---|---|
| MainMenu | 239 | 649k | 17 | 17 (0 with shadows) | 3 |
| Village_Main | 1987 | 6031k | 34 | 77 (0 with shadows) | 22 |
| Garden_Area | 897 | 2857k | 14 | 40 (0 with shadows) | 7 |
| Greenhouse_Area | 212 | 984k | 17 | 25 (0 with shadows) | 3 |
| Forest_Area | 831 | 4098k | 17 | 40 (0 with shadows) | 9 |
| Cottage_Interior | 31 | 83k | 12 | 3 (1 with shadows) | 4 |

## Village_Main
- should | Heavy scene | `-` | 6031k triangles at full detail | at (0.0, 0.0, 0.0)
- info | Overlap | `Environment/Decorations/Lanterns/Lantern_Post` | intersects Tree_Twisted_Lavender by 0.43 m | at (-21.0, 3.0, -13.8)
- info | Overlap | `Environment/Landmarks/Lantern_Tree/Mushroom_Giant_Red` | intersects Flower_Giant_Pink by 0.42 m | at (-9.0, 3.5, 47.0)
- info | Overlap | `Environment/Landmarks/Lantern_Tree/Flower_Giant_Pink` | intersects Lantern_Tree by 1.63 m | at (0.0, 3.7, 48.2)
- info | Overlap | `Environment/Landmarks/Whispering_Woods/Mushroom_Giant_Purple_Glow` | intersects Tree_Woods_Night by 0.33 m | at (-68.8, 6.9, 9.6)

## Greenhouse_Area
- info | Overlap | `Environment/Vegetation/Tree_Round_A` | intersects Tree_Twisted_Pink by 0.59 m | at (-27.5, 11.9, -45.4)

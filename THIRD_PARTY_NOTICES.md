# Third-party code

| Component | Used for | Source | License |
|---|---|---|---|
| **unity-dollar-recognizer** (David Li) – Unity port of the $1 Unistroke Recognizer | Spell gesture recognition (`Assets/Scripts/ThirdParty/DollarRecognizer/`) | https://github.com/dli7319/unity-dollar-recognizer | BSD 3-Clause (copy in `Assets/Scripts/ThirdParty/DollarRecognizer/LICENSE.txt`) |
| **$1 Unistroke Recognizer** (Wobbrock, Wilson, Li, UIST 2007) – original algorithm | Same | https://depts.washington.edu/acelab/proj/dollar/ | New BSD |
| **XR Interaction Toolkit + Starter Assets** (Unity) | Grab, ray, teleport, rig | Unity Package Manager | Unity package license |

Modification: `DollarRecognizer.cs` got one extra overload, `Recognize(points, useProtractor, allowedNames)`,
so that only our three spell shapes (circle, zig-zag, triangle) can be matched. It is marked in the file header.

"""S5 (decision D4, Tools/PlayTest/S5_spec.md section 3.4): the Acid Sprayer's reagent is pale yellow-white, not
green. Acid green is the aliens' colour code; our reagent glows a pale sulphur yellow (the steam it throws is cyan, a
VFX matter). Rebuilds Tower_Acid (T1, T2, T3A, T3B, same meshes, rig, clips and file names; only the accent colour
in the Albedo and Emission maps changes) by running build_towers2.py with its "acid" accent replaced.
The round-18 hybrid Corrosive Blast (build_towers3.py, a later continent) keeps its own palette.

Run: blender --background --factory-startup --python Tools/Blender/build_tower_acid_s5.py -- [--norender]
"""

import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import build_towers2 as T2  # noqa: E402

# Saturated enough not to burn out to white under bloom (build_towers2's note), clearly not signal yellow or amber.
REAGENT = (1.0, 0.9, 0.42)


def main():
    T2.GL["acid"] = REAGENT
    if "--" not in sys.argv:
        sys.argv.append("--")
    sys.argv += ["--only", "Acid"]
    T2.main()


if __name__ == "__main__":
    main()

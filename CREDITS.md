## Character mesh

Head.obj and Lead.obj are cropped, rescaled and simplified head meshes derived from the MakeHuman hm08 [base mesh](https://github.com/makehumancommunity/makehuman/blob/master/makehuman/data/3dobjs/base.obj). Released under [CC0](https://creativecommons.org/publicdomain/zero/1.0/) in September 2020 by Data Collection AB, Joel Palmius and Jonas Hauquier. The two versions use different triangle budgets for the audience and performer.

Art/madk1d.glb uses a modified subset of the same CC0 base with the [young adult morph](https://github.com/makehumancommunity/makehuman/blob/master/makehuman/data/targets/macrodetails/caucasian-male-young.target), originally by Manuel Bastioni and released as CC0 in September 2020. User-supplied photographs served as visual references only. The model contains vertex colors, no image textures.

To regenerate the GLB with Python 3 and NumPy, download the two linked MakeHuman inputs as mesh.obj and male.target in the same directory and run `python Art/sculpt.py <directory>` from the repository root.

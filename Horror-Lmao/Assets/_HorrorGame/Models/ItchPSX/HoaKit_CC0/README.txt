This is the free version: 39 of the 137 props. How to get the rest is at the end of this file.

HoaKit PSX Horror Props Pack, Standard (free) edition
============================================

39 props, free under CC0. The Pro edition has all 137 props and a .blend; Source adds the generator.

Contents
========
* Hospital (7): hospital_bed, wheelchair, iv_stand, iv_stand_empty, morgue_drawers_open, privacy_screen, door_hospital
* Asylum (4): cell_bed, filing_cabinet, lockers, desk_metal
* Manor (6): rocking_chair, doll_sitting, armchair, candles_melted, door_manor, door_frame
* Basement (4): shelf_jars, paint_cans, cardboard_boxes, bulb_hanging
* Industrial (4): oil_drum, pipe_straight, pallet, barrier
* Sewer and street (3): trash_bags, trash_can, rat
* Forest and graves (4): dead_tree_tall, barbed_fence, grave_fresh, tire_swing
* Nightmare (2): egg_cluster, tentacle
* Survival items (5): flashlight, battery_pair, key_old, first_aid_kit, note_paper

Formats
=======
* Models/GLB: one .glb per prop, texture embedded, nearest filtering set in the file. Best for Godot and the web.
* Models/FBX: one .fbx per prop (Unity, Unreal). The atlas PNG sits next to them.
* Models/OBJ: one .obj + .mtl per prop, the atlas PNG next to them.
* Textures/HoaKit_PSX_Horror_Atlas.png: the single 512 x 512 atlas every prop uses (64 tiles of 64 x 64 px).

Every prop: one mesh, one material, real scale (1 unit = 1 metre), origin at the base centre, transforms
applied, 12 to 967 triangles. props.csv lists every prop with its size and triangle count.

Getting the PSX look in your engine
===================================
* Set texture filtering to nearest / point and turn mipmaps off, or the pixels blur.
  Godot 4: select the material (or the scene import), Texture Filter = Nearest. Unity: Filter Mode = Point,
  Compression = None, Generate Mip Maps off. Unreal: Texture Group = 2D Pixels (unfiltered).
* Optional: render at a low resolution (320 x 240 or 640 x 480), use vertex snapping and affine texture shaders
  for the full PS1 feel. The meshes work just as well with ordinary lighting.

License
=======
CC0 1.0 Universal (see LICENSE.txt). Free for personal and commercial use, no attribution required.
Credit is welcome as "HoaKit by Hoa Pham".
Please do not re-upload or resell this pack unchanged as an asset pack.

Made entirely with code.

GET THE REST
  You have:    39 of the 137 props.
  Pro adds:    98 more props and the .blend file with the whole kit.
  Only in Pro: gurney, surgical lamp, bear trap, grandfather clock and piano.
  Picture:     What_Pro_adds.jpg in this folder
  Get Pro:     https://hoakit.itch.io/psx-horror-props-pack/purchase?price=4.99
  Every HoaKit pack in one purchase: https://hoakit.itch.io/hoakit-complete
  Broken, missing or not working in your engine? Write to hello@hoakit.dev and I will fix it.

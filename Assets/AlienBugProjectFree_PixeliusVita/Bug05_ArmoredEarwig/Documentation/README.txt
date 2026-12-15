Alien Bugs Free - Armored Earwig
Version 1.0.0  |  PixeliusVita  |  pixeliusvita@gmail.com

A free stylized fantasy creature from the Alien Bugs series. A plated earwig whose segmented body flexes in S-curves, with vertical tail pincers it rattles in warning.
Rigged, animated (idle + walk) and ready to drop into a URP project.

CONTENTS
AlienBugProjectFree_PixeliusVita/
  Bug05_ArmoredEarwig/
    Models/          Bug05.fbx (mesh, rig, 2 clips), Bug05_Mat.mat,
                     Bug05_Animator.controller, Bug05_BaseColor.png,
                     Bug05_Normal.png, Bug05_MetalRough.png
    Prefabs/         Bug05_ArmoredEarwig.prefab (Animator + CapsuleCollider)
    Demo/            Bug05_ArmoredEarwig_Demo.unity
    Documentation/   README.txt, AlienBugsFree_ArmoredEarwig_UserGuide.pdf
  PixeliusVita_Share/
                     Shaders, demo stage, demo scripts and UI sprites shared by every
                     Alien Bugs Free creature. Importing more free creatures merges
                     into this same folder.

QUICK START
1. Use a project with the Universal Render Pipeline (URP).
2. Open Bug05_ArmoredEarwig/Demo/Bug05_ArmoredEarwig_Demo.unity and press Play.
   Drag: orbit   Scroll: zoom   1 / 2 or the buttons: Idle / Walk   O: auto orbit
3. Drag Prefabs/Bug05_ArmoredEarwig.prefab into your scene.
   The Animator Controller starts in idle. Set the bool parameter "Walking" to true
   for walk_normal and back to false for idle (0.15 s blend):
       GetComponent<Animator>().SetBool("Walking", true);

SPECS
- 5,266 triangles, 2,635 vertices
- Generic rig, 29 deform bones, up to 4 weights per vertex
- Animations (30 fps, in place, seamless loops):
    idle          2.10 s
    walk_normal   0.47 s
- Walk ground speed: about 0.67 m/s at normal playback. Move the creature at this
  speed while walk_normal plays and the feet stay planted.
- Textures (PNG, 2048 x 2048): Base Color, Normal, Mask (R = AO, G = Roughness,
  B = Metallic)
- Material: Bug05_Mat on PixeliusVita/AlienBugFreeOmniCozyMobile

SHADER  (PixeliusVita/AlienBugFreeOmniCozyMobile)
- Optional normal and mask maps, PBR specular and reflections
- Outline, rim light, stylized clay lighting, tint
- Hit flash: _HitFlash (0 - 1) and _HitFlashColor. Use a MaterialPropertyBlock to
  flash one creature without touching the shared material.
- Dissolve: tick "Enable Dissolve" on the material, then drive _DissolveAmount (0 - 1).
- Works with Forward and Forward+, receives and casts shadows, fog.

COMPATIBILITY
- Unity 2022.3.62f3 or newer (built in Unity 6)
- Universal Render Pipeline (URP) only
- Demo scene works with both the Input Manager and the Input System

WANT THE FULL CREATURE?
The Armored Earwig comes from Alien Bugs Vol.1 (20 creatures). In Alien Bugs Vol.1 it has
16 animations (idle, tail rattle, walk slow / normal, run, sprint, 90 degree turns, 4 attacks, hit, stun, 2 deaths),
combat skills with VFX and a playable skill arena.
Search "Alien Bugs Vol.1" by PixeliusVita on the Unity Asset Store.

THIRD-PARTY
No third-party assets are included. The demo UI uses Unity's built-in font.

SUPPORT
pixeliusvita@gmail.com

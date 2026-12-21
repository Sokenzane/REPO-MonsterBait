# MB-07 · Monster Bait

[Design](#design) · [Pivots](#pivots) · [Motion](#motion) · [Cymbals](#cymbals) · [Fanfare](#fanfare) · [Loading](#loading) · [Rebuild](#rebuild) · [Checks](#checks)

## Design

[Rest](preview/rest.png) · [Cymbals](preview/cymbals.png) · [Trumpet](preview/trumpet.png) · [Back](preview/back.png) · [Scale](preview/scale.png) · [Flashlight](preview/flashlight.png)

MB-07 stands **0.300 m** tall. With the instruments hidden, its width is 0.204 m across the ear caps and its depth is 0.151 m from key to fingertips. The soles meet the floor at zero. The smooth crown gives it a contact surface for head spins.

I chose a rounded orange tin helmet with offset racing stripes, lightning-bolt ear caps and a small smile on smoked glass. The chest speaker echoes a sound wave. The stamped serial, chipped paint, slotted screws, cream mittens and pierced brass key give the toy its scale. Both eyes use the same neutral grey lens texture. The warm glow, brass shader, floor, silhouette and corridor lighting belong to the previews.

## Pivots

All positions below are in metres, **relative to the named parent**. Set local rotation to identity and scale to one. The root is midway between the feet. Blender uses +Z up and +Y forward. Unity uses +Y up and +Z forward. Left is the robot's left, at negative X in both systems.

| Node | Parent | Blender XYZ | Unity localPosition XYZ | Triangles |
|---|---|---|---|---:|
| Body | Item root | (0, 0, 0) | (0, 0, 0) | 1,072 |
| Head | Body | (0, 0, .160) | (0, .160, 0) | 1,440 |
| Eyes | Head | (0, 0, 0) | (0, 0, 0) | 248 |
| ArmL | Body | (-.076, .015, .130) | (-.076, .130, .015) | 528 |
| ArmR | Body | (.076, .015, .130) | (.076, .130, .015) | 528 |
| CymbalL | ArmL | (-.004, .042, -.069) | (-.004, -.069, .042) | 408 |
| CymbalR | ArmR | (.004, .042, -.069) | (.004, -.069, .042) | 408 |
| Trumpet | ArmR | (-.021, .0475, -.034) | (-.021, -.034, .0475) | 736 |
| Key | Body | (0, -.038, .110) | (0, .110, -.038) | 452 |

**5,820 triangles** in the file, 4,268 at rest, 5,084 during Cymbals and 5,004 during Fanfare.

The source uses absolute rest pivots in millimetres. Eyes share the neck pivot. The two grips are at (±.080, .057, .061) in Blender or (±.080, .061, .057) in Unity. The mouthpiece is at (.055, .0625, .096) in Blender or (.055, .096, .0625) in Unity.

## Motion

The axis swap reverses handedness. The signs below refer to positive coordinate axes and rotations applied in the parent's frame.

| Motion | Blender | Unity |
|---|---|---|
| Swing either hanging arm forward | +X | −X |
| Swing raised ArmL inward | −Z | +Y |
| Swing raised ArmR inward | +Z | −Y |
| Nod down | −X | +X |
| Look up | +X | −X |
| Wind key clockwise seen from behind | +Y | −Z |

For Unity, let `X(a)`, `Y(a)` denote `Quaternion.AngleAxis` in degrees around right and up. Products apply the rightmost rotation first. Keep rotations relative to Body so the whole toy can turn. Hide both instruments except during their respective shows. Reset the prop transforms when a show ends.

For Disco, the front centres of the lenses in Head-local Unity space are approximately (±.031, .069, .076). Use these for projector origins. For Breakdance, invert Body and raise its origin by .300 m with Head neutral to keep the crown on the floor.

## Cymbals

For the flat clap in the preview, first raise both arms, then swing inward. Use independent fractions `lift` and `close` in [0, 1]. Keep lift at one while closing. Let `s` be −1 on ArmL and +1 on ArmR.

```text
raise = X(-58.671307 * lift)
arm.localRotation = Y(-s * 36.642391 * close) * raise
cymbal.localRotation = inverse(arm.localRotation) * raise
```

Keep each cymbal's grip position fixed in its hand. The counter-rotation keeps the plates parallel. At contact the Unity grip centres are (±.031, .130, .0822012). Each striking face is 31 mm inward from its grip. The rims meet on X = 0 around (0, .130, .0822012) in Unity or (0, .0822012, .130) in Blender. The contact annulus spans radii 28–31 mm. The left face points along +X and the right along −X.

For a simple edge tap with both cymbal local rotations fixed at identity, use the same lift and stop the inward swing at **27.90413°** per arm. Going further with fixed wrists causes overlap.

## Fanfare

At rest the trumpet points forward and 11.31° down. Its pivot is the mouthpiece. Rotate around the grip by updating the child position as well as the child rotation. Use the same two-stage lift and close sequence as above. Keep the head neutral and ArmL down.

```text
grip = (.004, -.069, .042)
mouth = (-.021, -.034, .0475)
ArmR.localRotation = Y(-44 * close) * X(-74 * lift)
wrist = inverse(ArmR.localRotation) * X(-14 * lift)
Trumpet.localRotation = wrist
Trumpet.localPosition = grip + wrist * (mouth - grip)
```

The raised mouthpiece reaches (−.000239, .186645, .070687) in Unity body space, just clear of the lower visor. The bell points about 2.69° above horizontal. Reverse the sequence to lower it.

## Loading

- Decompress `assets/bait_mesh.bin.gz`. Read ASCII `BMV1`, then a little-endian Int32 count of nine. For each node read an Int32 name length, UTF-8 name bytes, vertex count and index count (both Int32), then the vertex and index arrays.
- Each vertex has eight Float32 values in order XYZ, normal XYZ, UV. Positions are pivot-local metres. Indices are Int32 triples. The stream already contains Unity axes and corrected winding. Preserve the split normals and UVs. Pivots and hierarchy come from the table.
- Decompress `assets/bait_atlas.bin.gz`. Read ASCII `BMA1`, then Int32 size 512 and 786,432 bytes of RGB24, bottom row first. Upload directly as a 512 × 512 sRGB texture. Use bilinear filtering and clamp. Four pixels of padding protect the tiles at modest mip levels.
- The atlas combines printed panels with shared colour ramps. A 48-ray hemisphere sample at each shaded corner selects the contact darkening on the ramps. The hidden instruments cast no permanent shadow on the toy. Tint and emit on Eyes independently.

## Rebuild

Run in PowerShell from the MonsterBait folder with the existing Python 3.13 environment, bpy 5.3.1, NumPy, Pillow and Windows Arial Bold. The painter can use Pillow from the base Python installation. The scripts use the project path relative to their own location. Run from the scratch directory to contain Blender's thumbnail cache.

```powershell
$py = 'E:\Projects\_Tools\blender-venv\Scripts\python.exe'
New-Item -ItemType Directory -Force _tmp | Out-Null
Push-Location _tmp
try {
    $oldResources = $env:BLENDER_USER_RESOURCES
    $env:BLENDER_USER_RESOURCES = Join-Path $PWD 'blender'
    foreach ($step in 'bake', 'verify', 'render') {
        & $py -B "../tools/blender/$step.py"
        if ($LASTEXITCODE) { throw "$step failed" }
    }
} finally {
    $env:BLENDER_USER_RESOURCES = $oldResources
    Pop-Location
}
```

For quick checks, pass `--draft` to `render.py` and optionally list shot names such as `rest trumpet`. Drafts go to `_tmp`. Full renders go to `docs/preview`. Blender 5.3.1 may print a deprecation warning about the glow compositor API scheduled to change in Blender 6.

## Checks

The verifier reopens both streams, checks the node order, counts, bounds, normals, winding, indices, UVs and neutral eye samples. It samples 41 poses per instrument path for shoulder and grip attachment, head clearance and prop clearance against the body. It checks rim contact, measures the rigid tap angle and samples the key every 5°. The six previews use the decoded geometry, UVs, normals and RGB atlas. Two consecutive bakes produced identical compressed files.

These checks cover the specified poses in Blender. Unity playback, runtime materials and physics remain untested.


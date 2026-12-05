# Encargo para Fable: animación del susto del Coro (Dead Frequency, Unity)

Responde siempre en español. Lee este documento entero antes de tocar nada.

## 1. Qué hay que hacer

Mejorar (o rehacer) la **animación del susto del Coro** en Unity. Tiene dos variantes según la **puerta izquierda** de la oficina (la del Coro) en el momento del ataque:

### Variante A: puerta ABIERTA (la que más hay que pulir)
Pelea en primera persona: el jugador se defiende con **sus propios brazos**, pero **el Coro siempre tiene la superioridad**.
Coreografía actual (respetar el orden, mejorar la ejecución):
1. El Coro entra **caminando tranquilo por el centro del hueco de la puerta** (pasos que no se cortan).
2. El jugador levanta los puños en guardia, temblando.
3. El Coro se para delante y se queda mirando; **sus tres cabezas rodean al jugador** (izquierda, arriba, derecha), nunca superpuestas.
4. El jugador le da dos puñetazos en el pecho: el Coro ni se inmuta.
5. Las cabezas se acercan con los cuellos estirados.
6. **Primer golpe con el libro: tira al jugador al suelo** (cámara cae de espaldas).
7. El Coro suelta el libro (cae al suelo), se inclina encima y **sigue golpeando a puñetazos** alternando manos, cada vez más rápido, con su **sonido de puñetazo**. El jugador intenta cubrirse desde el suelo y sus brazos van cediendo.
8. Grito final y fundido a negro.

### Variante B: puerta CERRADA (al usuario le parece "perfecta": NO cambiar la animación)
Golpes de metal contra la persiana → la revienta en pedazos → aparece en el marco → se lanza → te agarra del cuello y te estrella contra la **pared de enfrente** → caes al suelo → te levanta y te estrella contra el suelo dos veces → grito y negro.

## 2. Lo que ha pedido el usuario (todas las indicaciones, vigentes)
- El Coro **no puede atravesar paredes** ni muebles (se comprueba con `Physics.Raycast`/`SphereCast`; ver `SafeBack()`).
- **El Coro siempre domina**: los golpes del jugador no le hacen daño.
- **Las cabezas no se superponen**: rodean al jugador (`CoroPoser.surround`, `neckStretch`).
- **Las manos del Coro no se cruzan** al agarrar (IK por lado, `CoroPoser.ReachHands`).
- Sonidos:
  - Golpes contra la persiana: **choque de metal con metal, contundente** (capas `metal_hit_*` + `bang_*` + `metal_ring`).
  - Golpes contra el jugador: **puñetazo** (`punch_*`) + golpe sordo de cuerpo (`body_thud`). **Nada que suene a bate** (no usar `bang_*` ni `knock_*` en golpes al cuerpo).
  - Los pasos no deben cortarse.
- Brazos del jugador: mejorarlos (ahora: chaqueta oscura, puños cerrados, nudillos, reloj en la muñeca izquierda). Se pueden descargar modelos de internet (preferir CC0/CC-BY y anotar la atribución en `Assets/Resources/Audio/sfx/ATRIBUCIONES.txt` o `Assets/Resources/Props/ATRIBUCIONES.txt`).
- **Antes de meter cambios grandes, enseñar el resultado** (vídeo de demostración) al usuario.
- Entregar **vídeos de demostración con sonido** de cada variante.

## 3. Reglas del proyecto (obligatorias)
- **Unity es el juego principal**; no actualizar ni empaquetar la versión web.
- **No tocar la partida guardada** (PlayerPrefs `deadfrequency.save.v1`).
- No poner el nombre real ni el email del usuario en nada.
- Máximo 1 subagente a la vez. Solo un proceso de Unity abierto a la vez.
- **No probar la noche 10** (ya quitada de `run_tests.ps1`).
- Versión actual del juego: **1.1** (`MenuController.GameVersion` y `ProjectSettings/bundleVersion`).
- Cambios de historia → apuntarlos en el registro de historia (Claude Docs «Dead Frequency · Registro de cambios de historia»).

## 4. Archivos clave
| Archivo | Qué es |
|---|---|
| `dead-frequency-unity/Assets/Scripts/Night/Office/CoroScare.cs` | **El susto del Coro** (las dos variantes: `CalmKill` = abierta, `BreakIn` = cerrada), cámara guionizada, brazos, sonidos, escombros, libro. |
| `dead-frequency-unity/Assets/Scripts/Night/Office/Jumpscare.cs` | Lanza el susto (`Run`): si es el Coro y existe `Anchor_door_left_coro`, usa `CoroScare` con `office.DoorClosed(Side.Left)`. `Clear()` lo deshace. |
| `dead-frequency-unity/Assets/Scripts/Night/CoroPoser.cs` | Poses del Coro por huesos. Modo guion: `scripted`, `sLean/sSide/sReach/sDown`, `armRaiseL/R`, `forearmL/R`, `armInward`, `handIK`+`handTarget`+`handSpread`, `surround`, `neckStretch`, `sideKick`, `stareForce`. |
| `dead-frequency-unity/Assets/Scripts/Night/CoroRig.cs` | `CoroSpringBones`: ropa con muelles (capa, roquete, estolas, velos, rosario) + materiales HDRP del Coro (`Setup`). |
| `dead-frequency-unity/Assets/Scripts/Night/Office/PlayerArms.cs` | Brazos del jugador en primera persona: IK por mano (`target`, `weight`, `tremble`). |
| `dead-frequency-unity/Assets/Scripts/Night/Office/OfficeController.cs` | `ScriptedView` (el susto mueve la cámara), `DebugSetYaw`, puertas (`DoorClosed`, `SetDoor`). |
| `dead-frequency-unity/Assets/Scripts/Night/AutoShot.cs` | Modos de prueba: `-dfmode coroscare_abierta` / `coroscare_cerrada` graban fotogramas JPG a 30 fps + `sonidos.txt`; `-dfmode coro` = poses del Coro por sala. |
| `dead-frequency-unity/Assets/Characters/coro_v2.fbx` | Modelo del Coro con esqueleto (58 huesos; cabezas `head0..2`, cuellos `neck{i}_1..3`, libro con hueso `book`). |
| `dead-frequency-web/blender/coro_v2.py` | Genera el Coro (`blender -b -P coro_v2.py -- --export-only` → FBX; `-- --demo` → vídeo de muelles). |
| `dead-frequency-unity/Assets/Resources/Props/brazos.fbx` | Brazos del jugador; los genera `dead-frequency-web/blender/brazos_v1.py`. Huesos `upper/fore/hand/fingers.L/R`. |
| `dead-frequency-unity/Assets/Resources/Audio/sfx/` | Sonidos (`metal_hit_0..2`, `metal_crash`, `metal_ring`, `punch_0..4`, `body_thud`, `step_A_*`, `scream`…) y `ATRIBUCIONES.txt`. |

Coordenadas de Blender a Unity: Unity = (−Bx, Bz, −By); en los personajes el frente de Blender (−Y) es +Z en Unity.

## 5. Herramientas (en `D:\Juego de cloud\herramientas\`)
Blender 5.x (portable): `D:\Juego de cloud\herramientas\blender5\blender-5.3.0-windows-x64\blender.exe`, siempre a través de `herramientas\blender.ps1` (devuelve la ruta o ejecuta con los argumentos; respeta `$env:DF_BLENDER`). Su Python: `...\blender-5.3.0-windows-x64\5.3\python\bin\python.exe`; no hay Python del sistema. Respaldo: Blender 4.5 en `C:\Program Files\Blender Foundation\Blender 4.5\blender.exe`.
Unity 6000.6.8f1 en batchmode (lo lanza `u.ps1`).

```powershell
# Compilar el juego (sin abrir el editor)
& 'D:\Juego de cloud\herramientas\u.ps1' -Methods 'DeadFrequencyBuild.BuildWindows'
# Si cambias modelos/escena: montar todo y compilar
& 'D:\Juego de cloud\herramientas\u.ps1' -Methods 'DeadFrequencyBuild.SetupAll','DeadFrequencyBuild.BuildWindows'
# Compilar y grabar las dos variantes del susto (fotogramas en Pruebas_integracion\coroscare_*_<tag>\frames)
& 'D:\Juego de cloud\herramientas\scare.ps1' -tag v14
# Hoja de contacto para revisar fotogramas
& 'D:\Juego de cloud\herramientas\csheet.ps1' -Dir '<carpeta frames>' -Out '<salida.jpg>' -Every 20
# Montar el vídeo con sonido (fotogramas + sonidos.txt)
$b = & 'D:\Juego de cloud\herramientas\blender.ps1'; & $b -b -P 'D:\Juego de cloud\herramientas\encode.py' -- '<frames>' '<salida.mp4>' '<sonidos.txt>'
# Tests de regresión (sin la noche 10): deben dar todos PASS
& 'D:\Juego de cloud\herramientas\run_tests.ps1'
```
Vídeos actuales: `dead-frequency-unity/Pruebas_integracion/videos/susto_coro_puerta_abierta.mp4` y `..._cerrada.mp4`.

## 6. Cómo funciona por dentro (lo justo para no romperlo)
- `CoroScare` crea un `rig` en el mundo con el Coro (`coroHolder`) y una luz; mueve la cámara con `camPos/camRot/camKick` y `ApplyCam()` (que también actualiza los brazos con `UpdateArms()`).
- Ayudas: `Walk()` (pasos continuos con `stepPhase`), `Tween()` / `TweenSolo()`, `Hold()`, `Follow()`, `Hit(kick, red, sfx)`, `PlaySfx()` (que avisa a `SfxPlayed` para el audio de los vídeos), `HeadPoint()` (media de las tres cabezas), `NeckPoint()`, `CoroChest()`, `SafeBack()` (no atravesar paredes al retroceder), `DropBook()`, `Debris()`.
- El Coro entra siempre por `doorway` (centro de la persiana `Shutter_left` a ras de suelo).
- Orden de ejecución: `CoroPoser` (LateUpdate, orden −50) → `CoroSpringBones` (LateUpdate) → `PlayerArms` (LateUpdate, orden 50).
- Superposición de pantalla (oscuro / rojo) en `DrawCoroOverlay()`.

## 7. Pendientes conocidos / ideas
- Las manos del jugador a veces se ven raras de cerca; mejorar el modelo o buscar unos brazos CC0/CC-BY mejores.
- Los puñetazos del Coro en el suelo se leen sobre todo por la sacudida de cámara: que sus puños se vean llegar a la cámara.
- Animar los dedos (el hueso `fingers.*` existe pero el puño está modelado cerrado).
- Revisar el vídeo entero con sonido (hasta ahora se revisaron fotogramas sueltos).

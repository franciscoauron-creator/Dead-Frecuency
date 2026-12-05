# Dead Frequency — traspaso a un chat nuevo (2026-11-12)

Pega en el chat nuevo: «Lee `D:\Juego de cloud\TRASPASO_CHAT.md` y continúa desde ahí. Responde siempre en español.»

## Proyecto
- Terror tipo FNAF, 1991, León (España). Rol de Claude: director técnico/creativo.
- **Juego principal:** Unity 6.6 (6000.6.8f1) + HDRP 17.6 → `D:\Juego de cloud\dead-frequency-unity`
- **Web** `D:\Juego de cloud\dead-frequency-web`: solo herramientas (Blender `blender/build_art.py`, audio). NO actualizar ni empaquetar el juego web.
- Copia de seguridad previa a HDRP: `D:\Juego de cloud\backup_unity_pre_hdrp`
- Versión actual: **1.0** (menú muestra "v1.0").

## Reglas del usuario
- Siempre en español.
- No tocar la partida guardada (PlayerPrefs `deadfrequency.save.v1`).
- No poner su nombre real ni email en nada.
- **Máximo 1 subagente** a la vez.
- Descargas autorizadas: CC0 de Poly Haven y ambientCG, paquete HDRP, glTFast.
- Modo ponytail (nivel actual: lite): cambio mínimo; acabar cada respuesta con 1–2 líneas de lo no comprobado/riesgos.

## Pipeline (cómo integrar cambios de arte)
1. Blender: `build_art.py` modo `export_unity` → `unity_prep/Assets/Station/estacion.fbx`, `materiales.json`, `Textures/UV|Baked|PBR|PHExtra`.
   - Toggles env: `DF_OFFICE`, `DF_ARCHIVO`, `DF_PASILLOS`, `DF_SALAS` (aceptan `old`), `DF_HERO`.
   - Modos decals: `office_decals`, `archivo_decals`, `pasillos_decals`, `salas_decals`; comprobación: `*_check`.
   - Coordenadas: Unity = (−Bx, Bz, −By). La estación se exporta aplanada a mundo; solo se mantienen padres en `Shutter_*`, `Drawer_desk`, `Curtain_*`.
2. Copiar Station + Textures a Unity.
3. Re-fusionar los `unity_items` del Locutor (`blender/assets/char_locutor_v2/materiales.json`) en `Assets/Station/materiales.json` (quitar antes los `locutor_v2*`).
4. Si hay nuevos prefijos de decal, añadirlos en `Assets/Editor/DeadFrequencyLook.cs` (`DecalPrefixes`).
5. `scratchpad\u.ps1 -Methods 'DeadFrequencyBuild.SetupAll','DFWalkCheck.Run','DeadFrequencyBuild.BuildWindows'`
6. `scratchpad\run_tests.ps1` (9 pasadas, 85 comprobaciones).
   - Scratchpad antiguo (puede desaparecer): `C:\Users\shura\AppData\Local\Temp\claude\08d265a96faed150\c95e169a-bce0-4c97-a2f0-b825f592f021\scratchpad` — si no existe, recrear los scripts: abren Unity en batch con `-executeMethod` y lanzan el exe con `-dfshot <dir> -dfmode reposo|controles|ataque|victoria|noche|onair|deadfreq|perf [-dfnight N]`.
- Herramientas editor: `DFWalkCheck.Run` (23 salas alcanzables → `Capturas/alcance.txt`), `DFFloat.Run` (objetos flotando), `DFCurtainDiag.Run`.

## Estado del último build
- Build OK (1293 MB). Paseo: las 23 salas alcanzables.
- Tests: todo PASS **excepto noche 4** (2 FAIL: no llega a las 6 AM / muere). Causa probable: el 5 % de fundido aleatorio del fusible de puertas mientras Kila espera en la puerta. Propuesta pendiente de decidir con el usuario: eximir el fusible de puertas del fundido aleatorio mientras alguien espera en una puerta.
- FPS: bloqueados a 30, VSync forzado a off (`GameFlow.LockFrameRate`).

## Hecho en v1.0 (resumen)
- HDRP (Volumes `Resources/Render/DF_Noche|DF_CCTV|DF_UI`), brillo vía post-exposure (`DFBrightness`), ajustes de vídeo (brillo + pantalla completa) en menú y pausa.
- Oficina rediseñada (radio, TV y teclado hero), Locutor nuevo, archivo en 3 zonas (cintas / documentos / almacén del Coro tras cortina), pasillos oeste (técnico) y este ("noble"), antesalas, 6 salas re-texturizadas.
- Jugabilidad: fusibles se gastan ~40 % más rápido, reset 5 s (9 s fundido), >80 % desgaste → 5 % cada 2 s de fundirse; Coro más lento (Interval 8.5, RunTime 4.2) y se mueve aunque lo mires; Kila ya no mata al iluminarla.
- Audio: 15 frases grabadas de R integradas (noche 1 + contestador). Script `dead-frequency-web/audio/import_recorded.py` (con Python de Blender). Grabaciones en `dead-frequency-web\audio\grabadas\R`.

## Documentos (Claude Docs)
- Guion completo v2 + opciones capítulo 3: https://claude.ai/artifact/Wsx9CgjwWXc6HfpiW3jYn4
- Guion de grabación de R: https://claude.ai/artifact/UMqeqdbjH6s77p5QL5Rjbv
- Doblaje del Locutor: https://claude.ai/artifact/H9nfo6wc4gJohmoDueDGKe
- Historia antigua: https://claude.ai/artifact/9FNCRdVNsh1SjkBRs6LsqC

## PENDIENTE (en orden)
1. ✅ HECHO (12-11): Estudio v2 ampliado a 14×13 m (crece al sur, 7 filas), Vestíbulo v2; integrado, build OK, 85/85 tests. Texto antiguo: **Remodelar Estudio y Vestíbulo desde cero** (estilo AAA como oficina/archivo). Lo llevaba el subagente (parado por límite semanal hasta las 22:00). Estaba añadiendo hojas a `salas_decals`. Falta: renders en `renders_salas_v1/estudio_v2` y `vestibulo_v2`, un `export_unity`, informe, e integrar con el pipeline de arriba. En chat nuevo hay que relanzarlo (el subagente antiguo no se hereda); revisar primero qué dejó en `build_art.py`.
2. **Noche 3 = minijuego en el archivo, sin llamada:**
   - Empieza en modo libre (paseo). Mikel llega y dice algo tipo «quiero descubrir qué pasa aquí»; va a buscar al archivo/almacén.
   - Al entrar al archivo: **cinemática** de Mikel dejando una caja con cosas en la mesa.
   - Luego modo estático con **4 vistas fijas**: escritorio (cosas para leer y escuchar), el Coro, puerta del frente, puerta lateral.
   - **Coro:** tras la cortina; al abrirse, iluminar la de sus 3 caras que tiene ojos blancos brillantes. Al ahuyentarlo suena canto gregoriano.
   - **Locutor:** aparece en una de las 2 puertas y habla en una frecuencia aleatoria que hay que encontrar con el walkie para echarlo. Si no está en una puerta, no transmite.
   - **Objetivo:** escuchar todas las grabaciones y abrir todos los portafolios → fin.
   - Enseñar la mecánica del Coro (propuesta: nota de R en el primer portafolio).
   - Reutilizar: lógica de cortina de `AnimatronicPresenter` (`UpdateCurtain`), frecuencias de `RadioController`, `FirstPersonWalker` (paseo), `NightDirector`/`NightData`.
3. **Tras la noche 1:** la grabación pasa a ser una **llamada por walkie con R** con interfaz estilo "Codec" (original, no copia). Retrato de R = sombra. Retrato de Mikel basado en una foto que el usuario **aún no ha enviado** (pedírsela). Mikel tendrá frases de diálogo.
4. **Rehacer la intro en Unity**; los pasos deben ser sonidos de zapatos.
5. Opcional: verificar el cartel ON AIR en juego (material renombrado a `onair*`); decidir el fallo de la noche 4.

## Archivos clave
- `Assets/Scripts/Game/GameFlow.cs` (flujo, ajustes, guardado, FPS)
- `Assets/Scripts/Menu/MenuController.cs`, `Assets/Scripts/Game/PauseMenu.cs`
- `Assets/Scripts/Night/Core/PowerSystem.cs`, `AISystem.cs`, `NightData.cs`
- `Assets/Scripts/Night/Office/AnimatronicPresenter.cs`, `Assets/Scripts/Night/AutoShot.cs` (bot de pruebas)
- `Assets/Editor/DeadFrequencyBuild.cs`, `DeadFrequencyLook.cs`
- Memoria persistente: `C:\Users\shura\.claude\projects\D--Juego-de-cloud\memory\` (se carga sola en el chat nuevo).

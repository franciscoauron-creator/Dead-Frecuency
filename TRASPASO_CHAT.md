# Dead Frequency — traspaso a un chat nuevo (actualizado el 02-12-2026)

## Prompt para pegar en el chat nuevo

> Lee `D:\Juego de cloud\TRASPASO_CHAT.md` y continúa desde ahí. Responde siempre en español. Después de cada cambio, compila y pasa las pruebas automáticas (`herramientas\run_tests.ps1`, todas) y actualiza el vault de Obsidian (`D:\Juego de cloud\Obsidian\`). Dime siempre si lo has jugado a mano o solo con pruebas. Durante la noche solo se juega con el ratón: botones físicos y clic, sin teclado y sin notas ni pegatinas de ayuda.

## Reglas de fran
- Siempre en español.
- **Durante la noche solo se juega con el ratón**: botones físicos y clic. Nada de teclado ni de notas o pegatinas de ayuda.
- **Después de cada cambio**: compilar y pasar `run_tests.ps1` completo.
- **Obsidian siempre al día**: tras cada cambio, actualizar las notas afectadas del vault (`Obsidian\Estado del proyecto.md`, `Pendientes.md`, `Pruebas.md`, `Noches\Noche N.md`).
- Hay que decir siempre si algo se ha jugado a mano o solo se ha comprobado con pruebas.
- No tocar la partida guardada (PlayerPrefs `deadfrequency.save.v1`).
- No poner su nombre real ni su email en nada.
- Como mucho, dos subagentes a la vez, y **nunca compilando ni pasando pruebas a la vez** (comparten Unity y el exe).
- Mientras corren las pruebas, no mover la rueda del ratón sobre la ventana del juego (la radio lee el ratón real).
- Descargas permitidas: material CC0 de Poly Haven y ambientCG, el paquete HDRP y glTFast.

## Proyecto
- Juego de terror por noches, con cámaras y mandos. Ambientado en 1991 en la Estación Kilohercio (León). El protagonista es Mikel.
- **Juego principal:** Unity 6.6 (6000.6.8f1, licencia Personal) + HDRP 17.6, en `D:\Juego de cloud\dead-frequency-unity`. No usa git.
- **Guion que manda:** `GUION_GENERAL_definitivo.md` (28-11) y `PROMPT_MAESTRO_Dead_Frequency.md` (30-11). Propuesta aprobada de las noches 6-10: https://claude.ai/artifact/67Jngvq5NokNn321Sh83g4
- `dead-frequency-web`: ya no es el juego. Solo se usa como herramientas (Blender `blender/build_art.py` y audio).
- **Blender:** Blender 5.3 portable (`herramientas\blender5\blender-5.3.0-windows-x64\blender.exe`), siempre a través de `herramientas\blender.ps1`. Blender 4.5 sigue instalado como respaldo. Addon «MCP» de Blender Lab (localhost:9876; arranca solo al abrir Blender 5 con interfaz).
- **Obsidian:** el vault es `D:\Juego de cloud`; las notas están en `Obsidian\` (índice: `00 Índice.md`).

## Estado del juego (02-12-2026)
- **Las 10 noches se pueden jugar.** `GameFlow.LastNight = 10`; al ganar la 10 sale el final: «El sótano» con 612, 873 y 1404, y «El fémur» si falta alguno.
- Noches en 3D, sobre la escena del paseo (`Flow.IsWalkNight`): 3 archivo (`ArchivoNight`), 6 sala de control (`ControlNight`), 8 cabina del Estudio A (`CabinaNight`) y 9 sala del transmisor (`AntenaNight`). Las 6, 8 y 9 son una **primera versión**.
- Noche 5: EN DIRECTO (`OnAirBoss`). Noche 7: osciloscopio de la radio (R. en 1590 quieto, el impostor tiembla). Noche 10: `DeadFrequencyBoss` (corrupción, frecuencia muerta, PURGAR; empieza en el 25 % si la 9 no se calibró).
- Paquete visual del 02-12: noche más oscura (`DFBrightness.NightEV`), contorno en lo clicable (`DFOutline`), fusibles en blanco y negro (`FuseArt`, `FuseFlicker`), flexo orientado (`DeskLampFix`), bombilla que parpadea en el archivo (`FlickerLight`), minimapa con la planta real (`DFMinimapBake`), libreta de códigos (`CodeNotebook`) y medidor del desgaste de CALMAR en la radio.
- Mapa v2 (02-12): sin las 5 puertas falsas, atrezo de época, sala de grabación junto al control y sala del transmisor rehecha. DFWalkCheck: 24 de 24 zonas.
- **Último run_tests completo, todo PASS (02-12):** mandos 33 · n1 (1+28+4+4) · n2 5 · n3_archivo 12 · n4 5 · n5_onair 20 · n6_control 9 · n7_impostor 8 · n8_cabina 10 · n9_antena 12 · n10_jefe 15 · n10_noche 6.
- **A medias (02-12, al parar):** centrado de los textos de pantalla completa (la pantalla de las 6 AM, la caja de las cintas, los interludios y «clic para continuar»). Archivos: `HudController.cs`, `TutorialTape.cs`, `StoryGui.cs` (Wrapped centra por defecto) e `InterludePlayer.cs`. **Compila sin errores, pero todavía no se han pasado las pruebas ni se han hecho las capturas de después.** Las capturas de antes están en `Capturas\oscuro\comparar\6am_antes.png`, `cinta_antes.png` y `gameover_antes.png`.

## Cómo compilar y probar
1. Compilar: `& 'D:\Juego de cloud\herramientas\u.ps1' -Methods 'DeadFrequencyBuild.BuildWindows' -Tag 'nombre'`. Hay que buscar `error CS` en `dead-frequency-unity\Logs\hdrp\<Tag>_<Método>.log`.
2. Si cambia el arte (exportación de Blender), antes: `herramientas\mapa_v2_copiar_a_unity.ps1 -Export <carpeta>\unity_prep` y `u.ps1 -Methods 'DeadFrequencyBuild.SetupAll','DFWalkCheck.Run','DFMinimapBake.Run'`.
3. Pruebas: `& 'D:\Juego de cloud\herramientas\run_tests.ps1'` (15 pruebas; la lista y qué mira cada una están en `Obsidian\Pruebas.md`). Los resultados quedan en `dead-frequency-unity\Pruebas_integracion\<prueba>\estado.txt`.
4. Desde un chat en la nube hace falta una sesión de Remote Control en el PC para compilar y probar.

## Archivos clave
- `Assets/Scripts/Game/GameFlow.cs`: flujo de la partida, guardado, noches 3D y finales.
- `Assets/Scripts/Night/Office/`: `OfficeController`, `OfficeClicks`, `CctvController` (cámaras, fusibles y minimapa), `CodeNotebook`, `FuseFlicker`, `DeskLampFix`.
- `Assets/Scripts/Night/Radio/RadioController.cs`, `Transmissions.cs`: la radio, las cintas y las llamadas.
- `Assets/Scripts/Night/Core/`: `NightData` (las 10 noches), `NightDirector`, `AISystem`, `PowerSystem`.
- `Assets/Scripts/Night/ArchivoNight.cs`, `ControlNight.cs`, `CabinaNight.cs`, `AntenaNight.cs`: noches 3D. `Bosses/OnAirBoss*.cs`, `DeadFrequencyBoss.cs`: jefes.
- `Assets/Scripts/Night/AutoShot.cs`: el bot de pruebas (`-dfshot`, `-dfmode`).
- `Assets/Scripts/Render/`: `DFRender` (brillo y oscuridad), `DFOutline` (+ shaders en `Resources/Render`).
- `Assets/Editor/`: `DeadFrequencyBuild`, `DeadFrequencyLook`, `DFWalkCheck`, `DFFloat`, `DFMinimapBake`.

## Pendientes (en orden)
1. **Terminar el centrado de textos**: primero la pantalla de las 6 AM; después pasar `run_tests.ps1` completo, hacer las capturas de después (`6am_despues.png` y otras) en `Capturas\oscuro\comparar` y repasar el resto (CAM 6, noche 6, fin de noche, game over, interludios).
2. Modelos que faltan: Kila en las noches 3D (ahora solo se ven sus ojos), la pletina y el mando de tracking del terminal (noche 6) y el magnetófono de la cabina (noche 8).
3. Cintas y llamadas de R. de las noches 6, 8 y 9 (iban por la radio de la oficina y en 3D ya no suenan) y la cinta de la noche 10.
4. Jugar a mano las noches 6-10 para ajustar la dificultad. Las 6, 8 y 9 están muy oscuras.
5. El 2.º mapa en Blender (capítulo 3, el sótano) y su enemigo, **El Oyente**.
6. La bombilla del archivo es horneada: para que se apague del todo habría que pasarla a «mixta» y volver a hornear.
7. Lo que ya estaba pendiente: grabar frases nuevas de R (`GRABAR_voces_R.txt`), la llamada tipo «Codec» tras la noche 1, rehacer la intro y decidir si el paseo (WASD) también va solo con ratón.

## Documentos en Claude Docs (de chats anteriores)
- Propuesta de las noches 6-10: https://claude.ai/artifact/67Jngvq5NokNn321Sh83g4
- Guion completo v2: https://claude.ai/artifact/Wsx9CgjwWXc6HfpiW3jYn4
- Guion de grabación de R: https://claude.ai/artifact/UMqeqdbjH6s77p5QL5Rjbv
- Doblaje del Locutor: https://claude.ai/artifact/H9nfo6wc4gJohmoDueDGKe
- Historia antigua: https://claude.ai/artifact/9FNCRdVNsh1SjkBRs6LsqC
- Propuesta de mejoras del guion: https://claude.ai/artifact/FdEMcpqVKZxSuZ77qMJsGH

El traspaso anterior, del 12-11, se ha guardado como `TRASPASO_CHAT_2026-11-12.md`.

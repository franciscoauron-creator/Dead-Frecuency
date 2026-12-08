---
actualizado: 2026-12-08
tags: [pruebas]
---
# Pruebas

Vuelve al [[00 Índice]] · [[Estado del proyecto]]

## Compilar
```powershell
& 'D:\Juego de cloud\herramientas\u.ps1' -Methods 'DeadFrequencyBuild.BuildWindows' -Tag 'nombre'
```
El log queda en `dead-frequency-unity\Logs\hdrp\<tag>_DeadFrequencyBuild.BuildWindows.log`. Si aparece «error CS», no hay build. Tarda entre 1 y 7 minutos.

## Pasar las pruebas
```powershell
& 'D:\Juego de cloud\herramientas\run_tests.ps1'
```
Lanza el exe de `Build\Windows` una vez por prueba. Cada prueba deja `estado.txt`, `player.log` y sus capturas en `dead-frequency-unity\Pruebas_integracion\<prueba>\`. El límite es de 7 minutos por prueba.

| Prueba | Argumentos | Qué mira |
|---|---|---|
| mandos | `-dfmode mandos` | botones físicos, apuntar con el ratón, contornos, fusibles al 55 % y al 75 % |
| n1_reposo | `-dfmode reposo` | consumo en reposo |
| n1_controles | `-dfmode controles` | puertas, luces, cámaras, CAM 6, radio, REPELER |
| n1_ataque | `-dfmode ataque` | ataque del Locutor y GAME OVER |
| n1_victoria | `-dfmode victoria` | llegar a las 6 AM |
| n2_noche | `-dfnight 2 -dfmode noche` | la noche 2 entera con el bot |
| n3_archivo | `-dfarchivo` | las 4 vistas del archivo, los mandos de ratón y la sintonía del Locutor (margen ±35 kHz, señal y pitido; 08-12) |
| n4_noche | `-dfnight 4 -dfmode noche` | la noche 4 con el bot |
| n5_onair | `-dfmode onair` | el directo de la noche 5 |
| n6_control | `-dfcontrol` | noche 6 en 3D: vistas, tracking del terminal, el Coro y CALMAR, el Locutor (walkie) y Kila asomada en el PANEL (que se vea, que la linterna la eche solo desde esa vista) |
| n8_cabina | `-dfcabina` | noche 8 en 3D: reproducir, tensión, empalme, Kila en las butacas, el Coro (MEDIA 873) |
| n9_antena | `-dfantena` | noche 9 en 3D: calibración de fases, el Coro (ALTA 1404), el Locutor a las 4 AM, Kila en la escalera |
| n7_transmisor | `-dfn7` | noche 7 (transmisor): llamadas de R. y del falso R. tras 3 pitidos sin sintonizar, preguntas, ordenador, contraseñas, rompecabezas, impresión; el Coro (BAJA 612); el Locutor con más margen que en la 9 (frecuencia de 50 en 50, ±30 kHz, 14 s con la puerta abierta) (08-12) |
| n7_impostor | `-dfmode impostor` | noche 7: osciloscopio (R. quieto, impostor tiembla), llamadas de la otra voz en 7, 8 y 9, «Tú no eres R.» |
| n10_jefe | `-dfnight 10 -dfmode jefe10 -dfsincalibrar` | DEAD FREQUENCY: 25 % inicial, purgas, tramos 30/50/75 %, finales y GAME OVER |
| n10_noche | `-dfnight 10 -dfmode noche` | la noche 10 entera con el bot purgando |
| creditos | `-dfcreditos <carpeta>` | créditos del menú y del final (04-12) |
| historieta | `-dfhistorieta <carpeta>` | todas las viñetas de la historieta, una captura por viñeta (04-12) |
| intro | `-dfintro <carpeta>` | periódico, historieta y vídeo de la puerta (04-12) |
| sotano | `-dfsotano <carpeta>` | sótano con El Oyente: rig, patrulla, oído, investigar, escondites, memoria, conducto, esquinas; mide los fps al empezar (04-12) |
| carga | `-dfcarga <carpeta>` | pantalla de carga VHS entrando al sótano, 3 capturas (04-12) |
| menu | `-dfmenu <carpeta>` | menú 1.2: ruleta, giro, silueta, sin frases, versión (04-12) |
| muerte | `-dfmuerte <carpeta>` | pantalla de muerte: 10 casos (Locutor, Kila, Coro, Oyente, sin energía, señal y los textos más largos), una captura por caso con los botones REINTENTAR/MENÚ encima; comprueba que texto, retrato y botones no se pisan, que nada se sale y que el retrato no está reescalado (05-12) |

Para probar otro build sin tocar el de `Build\Windows` (p. ej. mientras fran juega): compilar con `-dfbuildout Build/WindowsX` (Unity en batch con `-executeMethod DeadFrequencyBuild.BuildWindows -dfbuildout Build/WindowsX`) y pasar `run_tests.ps1 -Exe <exe> -Root <carpeta de resultados>` (05-12).

Las pruebas con carpeta propia (`<carpeta>`) no llevan `-dfshot`, porque arrancaría la noche en modo «reposo».

## Probar a mano
Para jugar un minijuego concreto sin pasar por la noche entera: `Probar minijuegos.lnk` (ver [[Probar minijuegos]]).

## Reglas
- Después de cada cambio: compilar y pasar todas las pruebas.
- Mientras corren, no tocar la ventana del juego con el ratón, sobre todo la rueda.
- **Norma desde el 03-12-2026**: tras cada cambio se prueba **solo lo afectado** (`run_tests.ps1 -Solo mandos,n8_cabina`, con los nombres de la lista del script). La batería completa solo si fran la pide o si el cambio es grande (p. ej. el mapa v3 entero).
- Desde el 03-12-2026 van **en silencio**: el script pasa `-dfmute` y el juego (`DFTestMute`) apaga y pausa el audio en cualquier arranque de prueba (`-dfmute`, `-dfshot`, `-dfmode`).
- No compilar ni pasar pruebas a la vez desde dos sitios.

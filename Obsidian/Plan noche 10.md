---
actualizado: 2026-12-02
estado: plan (sin programar)
tags: [plan, noche]
---
# Plan técnico · Noche 10 y finales

Vuelve al [[00 Índice]] · [[Noche 10]] · [[Pendientes]] · Propuesta: [noches 6-10](https://claude.ai/artifact/67Jngvq5NokNn321Sh83g4)

## Lo que ya hay en el código
- `GameFlow.LastNight = 9`: al ganar la 9 sale el interludio `beta_end` («Noche 10 · En construcción»). `NightWon()` ya llama a `EndingId()` cuando `LastNight` es 10 o más.
- `GameFlow.EndingId()`: con las banderas `coro_baja`, `coro_media` y `coro_alta` → `ending_good` («El sótano»); si falta alguna → `ending_bad` («El fémur»). Los dos interludios ya están escritos en `NarrativeData`.
- `RadioController.SingCoroCode()`: en las noches 7, 8 y 9, al calmar al Coro deja una bandera pendiente (612, 873, 1404) que se guarda al ganar la noche.
- `RadioController.SetBossSignal(key, freq)` y `SetSpecial(SpecialAction)`: señal de jefe en el dial y botón especial junto a CALMAR/REALIMENTAR, pensado para **PURGAR**.
- `NightBoss`: base de los jefes; hoy solo crea `OnAirBoss` («onAir»). Su comentario ya prevé el tipo «deadFrequency».
- `NightData.Nights` no tiene entrada para la noche 10. `AISystem.CalmUses` ya da a CALMAR menos efecto con cada uso (×0,6 por uso).

## Qué hay que programar
1. **`NightData`**: añadir la noche 10, «DEAD FREQUENCY», con `Boss = "deadFrequency"`, agresividad 11 · 11 · 10 y energía ×1,15, más sus `CommunicationEvents` (cinta de R. y transmisión final). *Es un archivo de textos del guion: avisar antes de tocarlo mientras siga la tarea de textos.*
2. **`DeadFrequencyBoss : NightBoss`** (archivo nuevo, `Night/Bosses/DeadFrequencyBoss.cs`) y su línea en `NightBoss.Create`:
   - Corrupción de 0 a 100 %. Sube sola (unos 0,15 %/s, +50 % si hay dos o más animatrónicos en «puerta» u «oficina») y llega a 100 % = derrota (`Director` con la causa «boss»).
   - **Frecuencia muerta**: `SetBossSignal("dead", f)` con el bucle de aplausos del 83 (1610). Se desplaza ±10 kHz cada 2-4 s dentro de 600-1600.
   - **PURGAR** (`SetSpecial`): solo funciona si el dial está a ±LOCK_RANGE de la frecuencia muerta. Si acierta: −18 % de corrupción y la frecuencia salta a otro punto. Si falla: +6 % y la radio se calienta (enfriamiento como REALIMENTAR).
   - **Fallos por tramos**:
     - ≥ 30 %: cortes de cámara (`CctvController`, sin señal 1-3 s al azar).
     - ≥ 50 %: botones de las persianas intercambiados (en `OfficeClicks`, el verde baja y el rojo sube; solo el comportamiento, el dibujo no cambia).
     - ≥ 75 %: la radio se apaga sola a veces (`radio.SetOpen(false)`).
   - **Arrastre de la noche 9**: si la calibración de fases no quedó bien (bandera `n9_sin_calibrar` o la ausencia de `n9_calibrado`), se empieza con 25 % de corrupción.
   - UI mínima en el estilo de los fusibles: una barra de «CORRUPCIÓN» en blanco y negro, sin textos de ayuda.
3. **`GameFlow.LastNight = 10`**: las partidas que terminaron en la 9 (`completed`) tienen que poder jugar la 10. Hay que comprobar `CompleteCurrentNight`/`CanContinue`, porque hoy `completed=true` con `highestNight=9`. Al cargar, si `completed` y `highestNight==9`, poner `completed=false` y `currentNight=10`. **No tocar la partida guardada de fran a mano.**
4. **Finales** (`NightWon` en la 10): ya se resuelven con `EndingId()`. Falta la escena 3D del sótano («Continúa en el Capítulo 3»), que queda fuera de este plan; el interludio actual basta como cierre.
5. **Libreta de códigos** (propuesta, noches 7-9): ahora el número sale en un aviso. Hay que pasarlo a la libreta de la mesa (clic para abrirla), que servirá también para comprobar el orden en la 10.

## Pruebas automáticas nuevas
- `n10_noche`: `-dfnight 10 -dfmode noche` con el bot: llega a las 6 AM purgando (el bot sintoniza la señal muerta y pulsa PURGAR). Hay que comprobar que la corrupción baja al purgar, que cada tramo (30/50/75 %) activa su fallo y que 100 % da GAME OVER.
- `n10_finales`: forzar las banderas (`coro_*` todas o falta una) y comprobar que `EndingId()` da `ending_good` o `ending_bad` y que el interludio existe.
- Añadir las dos a `run_tests.ps1` y a [[Pruebas]].

## Orden propuesto
1. `DeadFrequencyBoss` y su prueba con `-dfnight 10`, sin tocar `LastNight` (se puede probar suelta).
2. Entrada de la noche 10 en `NightData`, cuando acabe la tarea de textos.
3. `LastNight = 10` y la migración de partidas, con una prueba que use un guardado falso (nunca el `deadfrequency.save.v1` real).
4. Libreta de códigos (noches 7-9).
5. Compilar, pasar `run_tests.ps1` completo y actualizar [[Noche 10]], [[Pendientes]] y [[Estado del proyecto]].

## Riesgos
- Que el intercambio de botones a ≥ 50 % rompa la prueba `mandos`: debe aplicarse solo si `NightBoss.Current` es DeadFrequency.
- La rueda del ratón real sobre la ventana mueve el dial durante las pruebas (ver [[Pruebas]]).
- `CalmUses` ya baja la eficacia: en la 10 no hay que sumarle más penalización.

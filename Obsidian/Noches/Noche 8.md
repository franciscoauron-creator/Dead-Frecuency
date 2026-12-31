---
noche: 8
titulo: "La cinta"
amenazas: "12 · 11 · 10"
energia: "×1,25"
frecuencias: "880 (emisión del 83), MEDIA 873"
estado: jugable
tags: [noche]
---
# Noche 8 · La cinta

#noche

- **Locutor · Kila · Coro:** 12 · 11 · 10
- **Energía:** ×1,25
- **Frecuencias:** 880 (emisión del 83), MEDIA 873
- **Resumen:** El Coro canta MEDIA: 873; bobina cara B.

## Lo que dice el guion
La cinta del directo, en la cabina: según avanza se oyen el saludo, el señor de la fila cuatro, «¡Que cortes!» y los golpes bajo los aplausos. Prieto canta 873. Después: cara B, y R. cuenta que encontró en Kila la cajita de Irene. Textos: [[Dialogos]].

## En el juego (31-12-2026): el escondite inglés
fran: «quiero cambiar las noches de minijuego […] que sea diferente a las noches normales pero que no pierda lógica y su toque de miedo». Eligió «un miedo distinto por noche». Esta es la primera; 3, 6, 7 y 9 siguen igual.

- **Qué hace el jugador**: en la cabina pone la cinta con un clic, sale por la puerta de la cabina y baja por el **pasillo lateral**, junto a las siete filas, hasta las puertas del auditorio, de donde vienen los golpes. Un clic en la marca del suelo (contorno de siempre) = un paso; son 12. Solo ratón, y la T para la libreta.
- **Kila** es la única enemiga. Cuenta de espaldas («un, dos, tres») y se gira: entonces no se puede mover el ratón ni pulsar. Desde el último «tres» hasta que mira hay 1,75 s (el último segundo, ya con las luces encendidas), más de lo que dura un paso ya empezado. El temblor de la mano no cuenta (1,8 % de la altura de la pantalla).
- **Fallos**: el primero la trae a 3,7 m, el segundo a 2 m y con el tercero alcanza a Mikel (GAME OVER). Viene andando, con golpe de sonido, y no hay ningún texto que explique la regla. Dejar pasar 16 s de cuenta sin avanzar también es un fallo (mientras se gira o mira no suma). Si está cerca y Mikel avanza, ella se aparta andando por delante.
- **Desde la mitad** ya no cuenta: solo suena su cajita de música, que se para justo antes de girarse, con ritmo irregular.
- **La cinta** es la última emisión de R. y el Locutor (fran, 31-12: «que termine mal, discutiendo R. y gritando al Locutor, y que al final se escuche un golpe, aplausos y que el Locutor diga gracias»). Tres tramos que avanzan con los pasos: una noche normal, se tuerce y la discusión. Textos en [[Dialogos]]. Baja mientras Kila cuenta y casi calla en el silencio que avisa; un grito solo empieza si acaba antes, y la cajita sigue sonando hasta entonces. Quien va deprisa se salta las frases de adorno; quien va despacio oye ruido de cinta. Oírla entera deja `n8_cara_a`. Audio seguido: ![[noche8_emision.wav]]
- **Las puertas**: termina la discusión, un golpe junto al micro, un segundo sin R., aplausos iguales con golpes debajo y «Eso no son aplausos». Luego paran los golpes, Kila se va andando por el vestíbulo, suena la cara B («Gracias, R. Desde ahora el programa es mío…»), y queda una sola respiración. Nadie sale de ninguna puerta.
- **El Coro no se ve nunca** (fran, 31-12: «no quiero que por la cara el coro aparezca, te diga los números y se vaya; quiero que tengas que cumplir alguna condición»). Si en la noche 4 se cazó su sombra (bandera `coro_sombra_media`), en la segunda mitad **Prieto canta 873 de fondo**, desde la oscuridad del escenario. Mientras canta, Mikel se queda escuchando y la cajita de Kila sigue: se para un rato después, así que la señal no se tapa. La frase queda escrita y, con la libreta abierta (T), la cuenta de Kila espera. Al ganar queda `coro_media`. Sin la sombra, la noche se termina igual, sin número. La condición se lee en un solo sitio: `CabinaNight.SombraCazada`.
- **La hora** va con el recorrido: 12 AM en la cabina, 5 AM en las puertas y 6 AM al terminar.
- **Fuera**: tensión, empalme, ojos en las butacas y el Coro en la puerta.
- **Voces nuevas** (Piper, sin ElevenLabs): `n8_kila_un`, `n8_kila_dos`, `n8_kila_tres`; la emisión, `n8_em_00` a `16`, con golpe, aplausos y ruido de cinta sintetizados (guiones en `herramientas/voces/emision_n8`). No hay risas grabadas, solo el subtítulo. **Los gritos de R. son lo más flojo**: suben de volumen y tono, pero Piper no actúa; falta que fran diga si valen o se graban con una voz real.
- **Código**: `Scripts/Night/CabinaNight.cs` (el movimiento de Kila está en un solo sitio: `KilaWalk`, `KilaMoving`, `Face` y `BeginTurn`); prueba en `CabinaTest.cs` (`n8_cabina`). Medidas de la sala: `Editor/DFEstudioPlano.cs`.
- **Dónde está**: `Build\WindowsN8`. No está instalada en `Build\Windows`. **Sin jugar a mano.**
- **Luz**: a oscuras mientras Kila cuenta (solo su silueta, la linterna y los carteles de SALIDA); al girarse se encienden todas las del estudio, y al volverse se apagan (`CabinaNight.Luces`). La linterna sigue al ratón.
- **Animación nueva de Kila** (1.3): `Marcha.Clavar` la deja sin respirar ni mover la cabeza desde que se gira hacia Mikel hasta que se vuelve (`CabinaNight.BeginTurn`).
- **Vídeo de referencia de la cinta** (fran, para buscar el sonido): clic en 2,0 s, corte a las puertas en 5,4 s y parada en 6,9 s; dura 8,9 s. Hoy no se mueve nada en la consola, al ponerla suena un interruptor corto y al pararla, nada. Se graba con `CabinaVideo.cs` (`-dfcabinavideo`) y `herramientas\noche8_cinta_video.py`. ![[noche8_cinta.mp4]]
- **Pendiente**: la sombra de la noche 4 la hace otro hilo; hasta que se junte con esta versión, en la campaña no se consigue el 873. Además, no hay magnetófono modelado en la consola ni hojas en el hueco de las puertas.

## Estudio A para esta noche (04-12-2026, Blender)
- Butacas más separadas (filas cada 1,15 m y pasillo central de 1,6 m), puerta nueva en la cabina (pared oeste, al sur) y humedades: goteras con charco, chorretones, moho y pintura abombada. Detalle en [[Pendientes]].
- Puntos de goteo: `N8_Gotera_0..6` (el 6 está en el techo de la cabina). Exportación: `herramientas\export_mapa_v3_n8\unity_prep`.
- Al pasarlo a Unity: en `CabinaNight` los ojos de Kila se separan 0,9 m por fila; ahora las filas están a 1,15 m. (Ya no aplica: los ojos se quitaron el 31-12.)

---
Fuente: [[GUION_GENERAL_definitivo]] · Anterior: [[Noche 7]] · Siguiente: [[Noche 9]] · [[00 Índice]]
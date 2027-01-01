---
noche: 7
titulo: "La otra voz"
amenazas: "10 · 9 · 8"
energia: "×1,2"
frecuencias: "1580 (llamada falsa), 1590 (R.), BAJA 612"
estado: jugable
tags: [noche]
---
# Noche 7 · La otra voz

> [!warning] 1-1-2027 (fran): el ordenador lleva **KILOS**, como el de la [[Noche 8]], con las mismas carpetas, contraseñas, rompecabezas e impresión de antes, ahora en ventanas. En el escritorio está [[Kila y la miel]], que da el **873**; no hace falta para acabar la noche. El Coro ya no canta el 612: lo de abajo sobre BAJA 612 queda sustituido. Código: `TransmisorPC.cs`, `AntenaNight.cs`, `KilosNoches.cs`. Compilado y con las pruebas automáticas pasadas ([[Pruebas]]); **sin jugar a mano.**

#noche

> [!done] Hecha (04-12-2026, tras la luz verde de las 16:53) · `AntenaNight` en modo noche 7 + `TransmisorPC.cs` · prueba `n7_transmisor` 29/29 (08-12) · **no jugada a mano**
> - **Dónde**: la sala del transmisor (la de la [[Noche 9]]). Tres vistas: TRANSMISOR, PUERTA y **ORDENADOR**. `Flow.IsWalkNight` incluye la 7. Amenazas iguales que en la 9 (Kila en los armarios / roba el walkie, el Coro en la puerta, que se echa con la linterna, el Locutor con su frecuencia), algo más lentas (×1,3). Al echar al Coro canta **BAJA 612** (bandera `coro_baja`, como antes).
> - **R. por el walkie**: suena «LLAMADA ENTRANTE», **tres pitidos y su voz (o la del falso R.) suena directamente**, sin sintonizar nada (cambio del 08-12; antes cada llamada llegaba en otra frecuencia y había que buscarla y mantenerla). Si Kila se lleva el walkie, no llama y la llamada en curso se corta.
- **Locutor con más margen (08-12)**: la primera vez llega a los 45-60 s (antes 26-39), avisa con pasos 10 s antes (antes 6), aguanta 40 s con la puerta cerrada (antes 25) y 14 s con ella abierta (antes 8), y vuelve cada 45-60 s (antes 32-52; ×0,8 desde las 4 AM). Su frecuencia es redonda, de 50 en 50 (650-1500); la barra SEÑAL la nota desde 450 kHz de distancia (antes 250) y basta con estar a ±30 kHz (antes ±10) durante 1,5 s. La [[Noche 9]] no cambia.
> - **Preguntas**: se elige 1 de 3 (de una lista de 6: el día del último directo, cuánta gente había, qué sonó por los altavoces, qué hay debajo de la estación, quién ordenó cortar, la frecuencia del Locutor). El verdadero contesta seguro y bien; el falso duda o falla («No existe ningún sótano, Mikel»). Hasta 2 preguntas; luego **SEGUIR SUS INSTRUCCIONES** o **COLGAR: NO ES R.** Al menos una llamada falsa por noche.
> - **Ordenador** (solo ratón, teclado en pantalla): carpetas EMISIONES, PERSONAL, MANTENIMIENTO, PAPELERA. Tres expedientes, cada uno con un documento verdadero y uno falso. R. dice dónde está la pista; la pista va cifrada:
>   1. ESCALETA_13-11 (verdadera) · pista PAPELERA/NOTA.TXT «SOSUALPA» al revés → APLAUSOS · falsa: ESCALETA_FINAL (DIRECTO).
>   2. PLANO_ESTUDIO_A (verdadero: trampilla → sótano) · pista PERSONAL/R/RECORDATORIO.TXT «TPUBOP», una letra hacia atrás → SOTANO · falso: INFORME_OBRAS_1979 (1979), «el edificio no tiene sótano».
>   3. REGISTRO_FASES (verdadero: las tres voces del Coro, en orden, abren el panel del Estudio A) · clave: día y mes del último directo → 1311 · falso: CIERRE 1991 (0000).
> - **Rompecabezas** al abrir: ordenar fragmentos por la hora (expedientes 1 y 3) o encender las 9 celdas (expediente 2). Luego **IMPRIMIR** → hoja impresa en pantalla. Se puede apuntar todo en la libreta (T).
> - **Consecuencias**: banderas `n7_docK_real` / `n7_docK_falso` y `n7_sin_sotano`. Cambian lo que dice Mikel al empezar la [[Noche 8]] (la escaleta) y la [[Noche 9]] (el plano o el informe), la pista de la 9 al cantar el Coro ALTA (si imprimiste el registro verdadero) y **el final**: con el informe «sin sótano» (sin el plano verdadero) o con dos documentos falsos, Mikel no busca la trampilla → «El fémur» aunque tengas los códigos (`GameFlow.FellForFakeR`).
> - La noche 7 antigua de oficina (filtro del osciloscopio, `R7Instructions`) queda fuera de la historia; sus pruebas siguen en la batería.

> [!todo] Rediseño pedido por fran (04-12-2026 16:37–16:42) · (el pedido original)
> - Ya no es una noche normal: pasa a la **sala del transmisor**, como la [[Noche 9]], pero con tareas en un **ordenador**.
> - Hay que **buscar archivos e imprimirlos**. Los documentos cuentan parte de la historia.
> - **R** habla por la **radio**; en cada instrucción, por las interferencias, **cambia de frecuencia** (hay que volver a sintonizar).
> - A veces habla el **falso R**: da ideas equivocadas y te hace creer que **no existe ningún sótano**. Si le sigues, los archivos que imprimes son **falsos**, y eso **repercute en los finales**.
> - Para saber cuál es el verdadero, el jugador le hace **preguntas antes de cada instrucción**.
> - Tareas: **navegar por carpetas**, **poner contraseñas** y **minijuegos sencillos de rompecabezas**.
> - Respuestas de fran (16:47):
>   1. **Amenaza** mientras trabajas: las mismas mecánicas que la [[Noche 9]].
>   2. Los archivos falsos cambian **más cosas que el final** (propuesta: 3 documentos; uno falso cambia diálogos de las noches siguientes, pistas de la noche 9 y del sótano, y el final).
>   3. **Preguntas a R**: el jugador las elige de una lista; el falso R falla o duda.
>   4. **Contraseñas**: R dice dónde buscar; el jugador descifra la pista para sacar la contraseña y la apunta en la libreta.
> - Lo de abajo describe la noche 7 actual (la que se va a sustituir). Ver también [[Reportes de fran (pruebas a mano)]].

- **Locutor · Kila · Coro:** 10 · 9 · 8
- **Energía:** ×1,2
- **Frecuencias:** 1580 (llamada falsa), 1590 (R.), BAJA 612
- **Resumen:** Trampa en 1580; el Coro canta BAJA: 612.

## Lo que dice el guion
Dos voces dicen ser R. y las dos empiezan «¿Me recibes?». Se distinguen preguntando. El R. de verdad no quiere saber su nombre; la otra le llama Mikel y niega el sótano. Al colgarle a la falsa: «Vale. Pero la voz ya la tengo.» Alonso canta 612. Después: en la libreta, un 1590 que Mikel no recuerda haber escrito. Textos: [[Dialogos]].

## En el juego (02-12-2026)
- **Filtro de suplantación**: cuando hay una llamada de «R.» sintonizada, el osciloscopio de la radio (sobre la rejilla del altavoz) dibuja su portadora. La de 1590 es una onda limpia y quieta; la de cualquier otra frecuencia tiembla y se desvía. No hay texto: hay que mirarla.
- La persiana falsa (`fantasma_n7`, 1580) ya existía. «Tú no eres R.» enfría los fusibles.
- La otra voz vuelve: `fantasma_n8` (1570, pide apagar la radio) y `fantasma_n9` (1580, pide abrir la puerta derecha).
- El Coro canta BAJA 612 de fondo, si se deshizo su sombra en la [[Noche 2]]. El jugador lo tiene que apuntar en su libreta (tecla T); el final «El sótano» mira lo apuntado.
- Prueba: `n7_impostor` (8 comprobaciones).

## Instrucciones de R. (02-12-2026, ampliación pedida por fran)
- Cada cierto tiempo, una voz «¿R.?» llama por radio. Primero hay que **sintonizarla y mirar el osciloscopio**: si es R. (1590), la portadora es limpia; si es el imitador, tiembla.
- La voz pide **buscar otra frecuencia y mantenerla 3 s** («busca el 740: es la línea de la persiana izquierda...»). Si era R., cumplirla enfría los fusibles y calma al Locutor. Si era el imitador, seguirla es caer en la trampa: el Locutor va a la puerta y el fusible de la radio salta.
- 5 instrucciones por noche (`R7Instructions`). Prueba: `n7_instrucciones`.
---
Fuente: [[GUION_GENERAL_definitivo]] · Anterior: [[Noche 6]] · Siguiente: [[Noche 8]] · [[00 Índice]]

> [!warning] 31-12-2026 (fran): el Coro ya no canta el 612 al echarlo. Se oye de fondo, sin que aparezca, solo si se deshizo su sombra en la [[Noche 2]]. Suena dos veces, y mientras no llega nadie.

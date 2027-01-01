---
noche: 4
titulo: "Tres voces"
amenazas: "6 · 5 · 3"
energia: "×1"
frecuencias: "610 (el Coro: «Canta con nosotros»), 1570 (trampa ¿R.?)"
estado: jugable
tags: [noche]
---
# Noche 4 · Tres voces

#noche

- **Locutor · Kila · Coro:** 6 · 5 · 3
- **Energía:** ×1
- **Frecuencias:** 610 (el Coro: «Canta con nosotros»), 1570 (trampa ¿R.?)
- **Resumen:** Entra el Coro. Empiezan a caerse las cámaras.

## En el juego (29-12-2026): el cuadro de detrás
- **Cuadro de cámaras** en la pared de detrás (`CamPanel`, noches 4, 5 y 10). Llevando el ratón al borde de la pantalla, Mikel se da la vuelta del todo. Diez pulsadores con piloto (verde bien, rojo caída, ámbar reiniciándose) y la palanca SOBRETENSIÓN.
- **Cámaras caídas**: las tira El Operador (abajo), con aviso sonoro; dos a la vez como mucho. La del generador no se cae. En el monitor sale «SIN SEÑAL» y en el mapa, tachada. Se pulsa su botón y vuelve en 5 s, que solo cuentan mirando al cuadro.
- **El Coro ya no se calma.** Al echarlo de la puerta con luz huye a cualquiera de las diez salas. Se le busca por las cámaras (lleva una luz que tiembla), se elige su cámara en el cuadro y se baja la palanca: 1,5 s de carga y vuelve al archivo. La sobretensión apaga siempre la cámara de esa sala, y la palanca tarda 8 s en volver. Si no se le encuentra en 12-16 s, sabotea.
- **Apagón** (fran: «quiero que la luz se vaya en todo el edificio y lo único que ilumine la oficina sean las cámaras»): cada sobretensión, acierte o no, hace saltar el fusible de la luz (`PowerSystem.Trip`). Todo el edificio queda a oscuras hasta reiniciarlo en la CAM 6 (9 s) y a la oficina solo la alumbra, tenue y verde, el cartel de SALIDA (31-12, fran; antes era el monitor, que ahora se apaga al bajarlo). Las cámaras siguen funcionando, con las salas casi negras; al Coro lo delata su luz, y el Locutor y Kila llevan otra muy tenue solo durante el apagón, para que se les intuya. Lo hace `OfficeDark`, y pasa igual si ese fusible se funde por desgaste, en cualquier noche de oficina.
- Para que no se junte todo, los fusibles se gastan menos: ×0,75 en las noches 4 y 5, ×0,7 en la 10. El Coro tarda 40 s en causar el apagón general.
- Pruebas: `panel`, `coro_salas` y `n4_noche`.

## El Operador (29-12-2026, instalado en `Build\Windows` el 30-12, 02:22)
- El cámara que vino a filmar la gala de 1983 y sigue grabando. Modelo de fran, hecho con Meshy. Sale en todas las noches de oficina desde la 4: la 4, la [[Noche 5]] y la [[Noche 10]].
- **Ahora las cámaras las tira él**, no se caen solas. Llega, filma unos segundos, se vuelve hacia la cámara, le parpadea el piloto rojo y la cámara se cae. No mata y no se le puede echar.
- Si se reinicia la cámara con él todavía en la sala, se cae otra vez: hay que esperar a que se vaya.
- Se le oye por el ruido del rollo cuando está en la cámara elegida, aunque no tenga imagen.
- Siempre va andando, por las puertas. Aparece una sola vez, donde no lo enseña ninguna cámara, y desde la 1 AM está siempre en alguna (los tramos que no se ven los pasa deprisa).
- Nunca está en las cámaras 3B y 4B (las puertas) ni en la 6 (el generador).
- Código: `Operador.cs`, `OperadorRuta.cs` (por dónde anda) y `OperadorCuerpo.cs` (cómo se mueve). Pruebas: `operador_*` en [[Pruebas]].

## Lo que dice el guion
Cinta: quiénes eran Alonso, Prieto y Cubero. Llamada del Coro en 610, con tres voces distintas (tararear calma; apagar enfurece). En 1570, ¿R.? da consejos y pide que Mikel hable: contestar calienta los fusibles, callar es lo correcto («Tímido. Como ella.»). Después: el puesto de vigilante no existe y una cinta firmada «R.» le manda al cajón del Estudio A. Textos: [[Dialogos]].

---
Fuente: [[GUION_GENERAL_definitivo]] · Anterior: [[Noche 3]] · Siguiente: [[Noche 5]] · [[00 Índice]]

## La sombra del Coro (31-12-2026)
> [!warning] 1-1-2027 (fran): descartada por ahora. Ya no sale; el modelo y el código se guardan (`SombraCoro.Activa`; `-dfconsombra` la enciende). Los números se consiguen en [[Kila y la miel]].

Con el fusible de la luz fundido hay una sombra de tres cabezas en una de las cámaras, difícil de ver. Si se sobrecarga su sala desde el cuadro de detrás, se deshace. Al ganar la noche, eso da el 873 (Prieto) en la [[Noche 8]], que se oye de fondo.

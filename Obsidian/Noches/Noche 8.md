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

## En el juego (02-12-2026), primera versión 3D
- Se juega en la **cabina del Estudio A** (escena del paseo, `CabinaNight`). Vistas fijas: PLETINA, ESCENARIO (el Locutor en su micro), BUTACAS y PUERTA del fondo.
- **La cinta del 880**: suena solo mientras se mantiene pulsado REPRODUCIR. La TENSIÓN sube; en rojo la cinta se parte y hay que **empalmarla** arrastrando un extremo hasta el otro. Mientras suena, el Coro se irrita y viene antes. Escuchar la cara A entera (90 s) deja la bandera `n8_cara_a` y el aviso «Gracias, R. Desde ahora el programa es mío».
- **Kila en las butacas**: dos ojos que avanzan una fila cada 6-10 s si no se mira a las butacas; mirándolos 2 s, retroceden. En la primera fila, GAME OVER.
- **El Coro** en la puerta del fondo: se le echa manteniendo la linterna sobre él (cada vez aguanta más). Al echarlo canta **MEDIA 873**, que se guarda al ganar (`coro_media`) y aparece en la libreta.
- Se gana a las 6 AM. Prueba: `n8_cabina` (10 comprobaciones).
- Pendiente: el modelo de Kila (por ahora solo se ven sus ojos), el magnetófono modelado en la consola de la cabina, y la cinta y la llamada de esta noche (briefing_n8, cinta_n8 y fantasma_n8 eran de la radio de la oficina).

## Estudio A para esta noche (04-12-2026, Blender)
- Butacas más separadas (filas cada 1,15 m y pasillo central de 1,6 m), puerta nueva en la cabina (pared oeste, al sur) y humedades: goteras con charco, chorretones, moho y pintura abombada. Detalle en [[Pendientes]].
- Puntos de goteo: `N8_Gotera_0..6` (el 6 está en el techo de la cabina). Exportación: `herramientas\export_mapa_v3_n8\unity_prep`.
- Al pasarlo a Unity: en `CabinaNight` los ojos de Kila se separan 0,9 m por fila; ahora las filas están a 1,15 m.

---
Fuente: [[GUION_GENERAL_definitivo]] · Anterior: [[Noche 7]] · Siguiente: [[Noche 9]] · [[00 Índice]]
# Guía de estilo — Historieta de fin de noche (narrada por Mikel)

Referencia analizada: `dead-frequency-unity/Assets/Resources/Story/Portraits/mikel.png`
(copia con fondo blanco en `meshy_modelos/mikel_retrato_pixel.png`).

## 1. Qué tiene el retrato de Mikel

| Rasgo | Observación |
|---|---|
| Lienzo | 1024×1024 px, RGBA, fondo negro puro. |
| Tamaño de píxel | Bloques de ~8 px → equivale a un sprite de **~128×128 píxeles lógicos** ampliado ×8. La rejilla no es exacta (los bordes tienen antialias y ruido de generación), así que **no se puede usar tal cual como sprite**: hay que redibujarlo o reducirlo a 128×128 con vecino más cercano y limpiar. |
| Contorno | Línea de 1 píxel lógico, negra (`#060606`) en la silueta exterior; por dentro, contorno "coloreado" marrón muy oscuro (`#2a1206`/`#502111`) en ojos, nariz, boca y mandíbula. |
| Sombreado | Por bandas (cel shading) de 3-4 tonos por material, sin degradados suaves. Luz cálida frontal-superior (como de flexo/lámpara de sodio): la piel va de amarillo-naranja a teja. Ojeras marcadas y gota de sudor = cansancio. |
| Volumen | Pelo en mechones verticales con 4 tonos; la sudadera casi plana, con un único brillo azul y zonas marrones de rebote de luz. |
| Ambiente | Retrato centrado, de frente, plano medio corto (cabeza y hombros), mirada perdida, sin fondo. |

## 2. Paleta cerrada (29 colores distintos)

Todos los píxeles de las viñetas salen de esta lista (sin fundidos ni transparencias).
Los de Mikel están medidos sobre el retrato.

**Mikel**

| Uso | Hex |
|---|---|
| Piel — luz | `#f6ba42` |
| Piel — medio | `#ea8a2a` |
| Piel — sombra | `#ae5417` |
| Piel — sombra honda / ojeras | `#5a1e12` |
| Pelo — brillo | `#d2961e` |
| Pelo — medio | `#9e6613` |
| Pelo — medio oscuro | `#7e4e12` |
| Pelo — sombra | `#4e2a06` |
| Sudadera azul marino | `#12122a` |
| Sudadera — brillo | `#1e1e2a` |
| Sudadera — rebote marrón | `#522f19` |
| Camiseta morada / sombra | `#72365a` / `#361e36` |
| Cremallera, cordones | `#c68534` |
| Contorno exterior | `#060606` |
| Contorno interior (rasgos) | `#2a1206` |

**Escenarios y acentos**

| Uso | Hex |
|---|---|
| Cielo nocturno | `#12122a` |
| Ciruela (sombra fría, siluetas) | `#2a1e2a` |
| Ladrillo / baquelita | `#2a1e1e` |
| Suelo, rincones | `#120606` |
| Madera / luz / brillo | `#4e2a06` / `#7e4e12` / `#8a5a12` |
| Metal (4 tonos) | `#8c8b86` `#4a4a48` `#2a2a2a` `#1e1e1e` |
| Rojo oscuro (El Oyente, avisos) | `#8a1a1a` |
| Rojo muy oscuro (marcos, resplandor) | `#5a0f0f` |
| Blanco hueso (texto, ojos) | `#ecebe6` |

Reglas de color:
- El **rojo** solo aparece para lo que viene de la radio o de El Oyente (aguja, piloto del mástil, su voz, resplandores). Mikel y su mundo son cálidos (ámbar) o fríos (azul/ciruela).
- Los degradados se hacen con **trama ordenada Bayer 4×4** entre dos colores vecinos de la paleta (cielo, resplandores, luz de lámpara).

## 3. Formato de viñeta

- Lienzo base **320×180** (16:9). Se exporta ampliado **×4 = 1280×720** con vecino más cercano (sin suavizado). Para 1080p usar ×6 (1920×1080).
- Un píxel lógico = 4 píxeles de pantalla. Nada de rotaciones o escalados intermedios: todo se dibuja ya en 320×180.
- Personajes: Mikel de cuerpo entero mide **~40 px** en planos generales; en plano medio la cabeza mide **~30 px** de alto. El retrato de diálogo (128×128) se reserva para primeros planos.

### Encuadres recomendados
1. **Plano general** (situar): horizonte bajo, mucho cielo/oscuridad, Mikel pequeño (viñeta 1).
2. **Plano detalle cenital** (objeto clave): el objeto ocupa el centro, entra la mano de Mikel por un borde, viñeteado oscuro hacia las esquinas (viñeta 2).
3. **Plano medio en interior** (susto): fuente de luz roja/ámbar a un lado, Mikel iluminado de lado (mitad de la cara en `#5a1e12`), ventana fría al fondo (viñeta 3).
- Regla de terceros; la cartela nunca tapa la cara ni el objeto clave.

## 4. Texto

### Tipografía pixel
- Fuente propia **5×7 en mayúsculas** (caja de 9 filas: 2 para tilde + 7 de letra), 1 px de separación entre letras, interlineado **11 px**.
- Incluye `Á É Í Ó Ú Ü Ñ ¿ ¡ « »` y dígitos. Muestra completa: `historieta_paleta_fuente_x4.png`. Definición en `scripts/historieta.py` (diccionario `G`).
- Todo en MAYÚSCULAS, con tildes siempre.

### Cartela de narración (voz de Mikel, en pasado)
- Rectángulo negro `#060606`, marco de 1 px `#5a0f0f` a 1 px del borde, margen interior 5 px.
- Texto `#ecebe6`. Ancho típico 136–176 px (≈ 22–28 caracteres por línea), máximo 3–4 líneas.
- Colocación: esquina superior (izquierda o derecha) o franja inferior.
- Tono: frases cortas, primera persona, sin explicar el monstruo. Ej.: «AMANECÍA SOBRE LEÓN.»

### Bocadillo de voz de la radio / El Oyente
- Rectángulo de esquinas recortadas, fondo negro, **borde y texto rojo `#8a1a1a`**, rabillo triangular hacia el altavoz.
- Ancho máx. 110 px de texto.

### Onomatopeyas
- Globo dentado (estrella irregular), fondo negro, borde y texto blanco hueso: `KSSSHHH...`, `CLIC`, `BZZZ`.

## 5. Archivos de prueba

| Archivo | Contenido |
|---|---|
| `vineta_01_amanecer_320x180.png` / `_x4.png` | Mikel sale de la emisora Kilohercio al amanecer. |
| `vineta_02_caja_320x180.png` / `_x4.png` | La caja con 5.000 pesetas (billetes genéricos, no copian el diseño real). |
| `vineta_03_radio_320x180.png` / `_x4.png` | La radio del dormitorio se enciende sola. |
| `historieta_paleta_fuente_x4.png` | Muestras de paleta y fuente. |
| `scripts/historieta.py` | Generador (numpy, se ejecuta con el Python de Blender). |

Pendiente / a decidir: las viñetas son de prueba (dibujadas por código); para la versión final conviene que un artista las repase a mano sobre esta misma paleta y rejilla, y redibujar el retrato de Mikel a 128×128 limpio.

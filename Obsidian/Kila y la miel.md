---
actualizado: 2027-01-01
tags: [minijuego]
---
# Kila y la miel

Minijuego de las noches [[Noche 6|6]], [[Noche 7|7]] y [[Noche 8|8]] (fran, 1-1-2027). Es la manera de conseguir los números del sótano. Vuelve al [[00 Índice]].

## Cómo es
- Un juego 2D de 16 bits dentro del ordenador: icono `KILA_Y_LA_MIEL` en el escritorio de KILOS. Se juega como Kila en un bosque grande.
- Solo ratón (Kila va hacia donde se mantiene pulsado). En la noche 8 vale también WASD.
- **Un tarro de miel por noche.** Está en uno de tres sitios, al azar. Con él hay que volver a la **casa del centro**; sin él, la casa no abre. Una abeja hace de guía.
- El Locutor ronda por el bosque y se queda quieto cuando se le mira. Cada noche da más miedo, y la vuelta a casa es lo peor.
- La noche se para mientras se juega.
- **Al entrar en la casa**: todo a oscuras, sin poder salir del ordenador; aparecen los números en la pantalla negra, 2 o 3 s, y todo vuelve a la normalidad.

| Noche | Número | Bandera |
|---|---|---|
| 6 | 612 | `coro_baja` |
| 7 | 873 | `coro_media` |
| 8 | 1404 | `coro_alta` |

- **No es obligatorio.** La noche se acaba igual sin él; si falta algún número, sale el final malo. El jugador apunta los números en la libreta (T), y cuentan en ese orden.

## Código
- `KilaBosqueJuego.cs` (reglas y dibujo) y `KilaBosqueSonido.cs` (música y efectos sintetizados): C# puro, sin Unity.
- `KilaBosque.cs`: lo mete en el ordenador. `Kilos.cs`, `KilosPinta.cs` y `KilosNoches.cs`: el sistema y los archivos de la 6 y la 7.
- Dibujos: `Arte/nuevo/scripts/kila_bosque_dibujos.py` → `Resources/UI/KilaBosque/dibujos.bytes`.
- Prueba fuera de Unity: `herramientas/kila_bosque_prueba` (un bot juega los tres niveles).

## Estado
- Fuera de Unity, el bot termina los tres niveles con 6 mapas distintos cada uno, en 33 a 57 s.
- **Compilado en Unity y probado con pruebas automáticas (1-1-2027)** en las noches 6, 7 y 8, y la 8 hasta los finales: ver [[Pruebas]]. Capturas revisadas.
- **Sin jugar a mano** y nadie ha escuchado todavía la música.
- Para jugarlo a mano: copia del juego en `D:\Juego de cloud\dead-frequency-unity\Build\WindowsKila` (`-dfcontrol` la 6, `-dfn7` la 7, `-dfsala` la 8). También está en el botón de la noche 8 de [[Probar minijuegos]]; los de la 6 y la 7 faltan.

## Capturas
Son de las pruebas automáticas (1-1-2027).

![[kila_miel_ordenador_noche6.jpg]]
![[kila_miel_ordenador_noche7.jpg]]
![[kila_miel_titulo.jpg]]
![[kila_miel_tarro_noche8.jpg]]
![[kila_miel_numero.jpg]]

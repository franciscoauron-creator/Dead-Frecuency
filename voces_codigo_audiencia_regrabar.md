# Voces del «código de audiencia» (noche 5): frases para regrabar

> **Hecho el 29-12-2026** con Piper (voz es_ES sharvard, hombre, CC BY 3.0). fran no quiere usar ElevenLabs. De cada número se hicieron 27 tomas (`herramientas\voces\tomas.py`) y se eligió la que mejor entendía el reconocedor de Windows (`elige.ps1`): 10 de 10. Lo de abajo queda como historia.

**Situación (04-12-2026).** Estas 12 frases se oyen en la noche 5 y salen ahora de las voces de Windows (OneCore, «Pablo»). Repartir ese audio con el juego tiene una licencia dudosa, así que conviene regrabarlas con ElevenLabs desde la cuenta de pago de fran. Desde este PC no hay acceso a ElevenLabs: no hay clave de API, y las voces anteriores se generaron a mano en la web y se descargaron.

**Intento de sustituto propio.** Probé una voz sintetizada por formantes, sin material de terceros: `herramientas\voz_codigo\sintetiza_codigo.py`. El reconocedor de voz de Windows en español la usé como juez. Con la voz de Windows acierta 10 de 10 dígitos; con mi síntesis, 0 o 1 de 10. No se entiende lo bastante para un código que hay que teclear, así que **en el juego siguen, de momento, las voces de Windows**.

## Cómo grabarlas

- **Voz:** la misma voz «Loquendo/robot» de los avisos de la radio: masculina, neutra, monótona, como un locutor automático de los 80.
- **Pausas:** una frase por archivo, con 0,1 s de silencio delante y detrás.
- **Formato:** MP3 o WAV mono.
- **Destino:** `dead-frequency-unity\Assets\Resources\Audio\voice\` con el nombre exacto de la tabla. Sustituye al archivo que haya con ese nombre; si cambia la extensión, borra o mueve el anterior.
- **Tratamiento de radio:** si se quiere el mismo que el resto de voces, `dead-frequency-web\audio\build_audio.py` (grupo «loquendo»).

| Archivo | Texto |
|---|---|
| code_intro | Código de audiencia. |
| code_repeat | Repito. |
| code_0 | Cero. |
| code_1 | Uno. |
| code_2 | Dos. |
| code_3 | Tres. |
| code_4 | Cuatro. |
| code_5 | Cinco. |
| code_6 | Seis. |
| code_7 | Siete. |
| code_8 | Ocho. |
| code_9 | Nueve. |

## Comprobación

Para comprobar si los dígitos se entienden:

```powershell
& 'D:\Juego de cloud\herramientas\voz_codigo\reconoce.ps1' -Dir '<carpeta con code_0..9>' -Ext mp3
```

Ojo: el reconocedor solo lee WAV, así que para usarlo hay que convertir antes los MP3. Después hay que pasar la prueba `n5_onair`.

# Voces locales con Piper

Voz: `es_ES-sharvard-medium` (castellano de España, dos voces: `M` hombre y `F` mujer). Licencia CC BY 3.0: hay que citarla en los créditos.

Uso, desde `D:\Juego de cloud`:

    herramientas\blender5\blender-5.3.0-windows-x64\5.3\python\bin\python.exe -I herramientas\voces\decir.py lista.tsv salida --voz M --tono -2 --ritmo 1.15 --radio 0.6

- `lista.tsv`: una frase por línea, `nombre<TAB>texto`, y opcionalmente un tercer campo con opciones solo para esa frase.
- `--tono` en semitonos (negativo, más grave), `--ritmo` más de 1 habla más lento, `--viveza` más alta varía más, `--radio` de 0 a 1.
- `--frase` pone ese silencio (segundos) entre frase y frase; `--cinta` de 0 a 1 la hace sonar a casete; `--boton ini` o `fin` añade el golpe de tecla. Es lo que lleva la cinta de la noche 1; su soplido de fondo es `voice\cinta_fondo.wav` (función `fondo`).
- Evitar palabras repetidas seguidas en el texto («uno, dos, uno, dos»): Piper las dice mal.
- Piper no actúa: la emoción hay que sacarla de la puntuación, el ritmo y el tono. Conviene que alguien lo escuche.

Reinstalar (`herramientas\piper` no está en git): `pip install --target herramientas\piper\lib piper-tts` y copiar en `herramientas\piper\voz` el `.onnx`, el `.onnx.json` y el `MODEL_CARD` de
https://huggingface.co/rhasspy/piper-voices/tree/main/es/es_ES/sharvard/medium

# Dead Frequency

Juego de terror en Unity (6000.6.8f1 + HDRP).

**Para jugar sin compilar:** el build de Windows se publica en el repositorio público [Dead-Frequency-Descargar](https://github.com/franciscoauron-creator/Dead-Frequency-Descargar/releases/latest).

## Qué hay en este repositorio

| Carpeta | Contenido |
|---|---|
| `dead-frequency-unity/` | El proyecto de Unity: `Assets`, `Packages`, `ProjectSettings`, `Docs`, `AudioPrevio` y `Arte` (arte fuente). |
| `Obsidian/` y `.obsidian/` | El vault de Obsidian con el estado del proyecto, las noches y los pendientes. La raíz del repositorio es la raíz del vault. |
| `*.md` en la raíz | Guion, diálogos, licencias y traspasos. |
| `herramientas/` | Scripts propios (Python, PowerShell, JS) y `voz_codigo`. |
| `meshy_modelos/` | Modelos y texturas originales generados con Meshy. |
| `Recursos/` | Mapa de la estación y referencias. |
| `backup_voces/` | Copias de las voces originales. |
| `dead-frequency-web/` | El prototipo web anterior (sin la carpeta `blender`). |

## Qué se ha dejado fuera

- Lo que Unity regenera: `Library`, `Temp`, `Obj`, `Logs`, `UserSettings`, `Build`.
- Salidas de pruebas y capturas: `dead-frequency-unity/Capturas`, `dead-frequency-unity/Pruebas_integracion`.
- Programas que se reinstalan: `herramientas/blender5`, `herramientas/stt_venv`.
- Exportaciones y copias de mapas: `herramientas/backup_mapa`, `herramientas/export_mapa_*`, `herramientas/backup_blender45`, `dead-frequency-web/blender`.
- `Recursos/Audacity`, la papelera (`_papelera_*`), los accesos directos `.lnk`, la carpeta `.claude` y los archivos `.bak`.

## Clonar

Los binarios (modelos, texturas, audio, vídeo, `.blend`, `.zip`...) van en **Git LFS**, así que hay que tener Git LFS instalado:

```
git lfs install
git clone https://github.com/franciscoauron-creator/Dead-Frecuency.git
```

Al abrir `dead-frequency-unity` con Unity, la carpeta `Library` se vuelve a generar sola (tarda un rato la primera vez).

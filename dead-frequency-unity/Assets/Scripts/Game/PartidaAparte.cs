// Las pruebas automáticas guardan en una partida aparte (01-01-2027): fran puede jugar mientras corren.
// Con -dfmute o cualquier modo de prueba (DFTestMute.Active), la partida, los ajustes y la libreta van a claves acabadas
// en «.prueba». La primera lectura sale de la partida de fran; a partir de ahí no la toca. run_tests.ps1 borra las claves
// «.prueba» antes y después, y sabe que este juego las usa por StreamingAssets/partida_aparte.txt.
using UnityEngine;

namespace DeadFrequency
{
    public static class PartidaAparte
    {
        const string Sufijo = ".prueba";

        public static string Get(string key)
        {
            if (DFTestMute.Active && PlayerPrefs.HasKey(key + Sufijo)) return PlayerPrefs.GetString(key + Sufijo, "");
            return PlayerPrefs.GetString(key, "");
        }

        public static void Set(string key, string valor) => PlayerPrefs.SetString(DFTestMute.Active ? key + Sufijo : key, valor);
    }
}

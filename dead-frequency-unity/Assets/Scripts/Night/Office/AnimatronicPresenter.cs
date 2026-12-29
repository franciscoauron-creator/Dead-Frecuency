// Coloca los tres animatrónicos en los Anchor_* de la sala donde los tiene la IA (Night.AI.RoomOf).
// En las puertas de la oficina solo se ven con la luz del pasillo encendida (como en el juego web).
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    [DisallowMultipleComponent]
    public class AnimatronicPresenter : MonoBehaviour
    {
        [Header("Modelos (los asigna el script que monta la escena)")]
        public GameObject locutorModel;
        public GameObject mascotaModel;
        public GameObject coroModel;

        [Header("Orientación")]
        [Tooltip("Gira cada personaje para que mire a la cámara de su sala (o al jugador en las puertas).")]
        public bool faceCamera = true;
        [Tooltip("Grados extra si el modelo no mira a su +Z local (p. ej. 180 si mira a -Z).")]
        public float locutorYawOffset = 0f;
        public float mascotaYawOffset = 0f;
        public float coroYawOffset = 0f;

        [Header("Puertas")]
        [Tooltip("false = en la puerta solo se ve con la luz del pasillo encendida.")]
        public bool showAtDoorWhenDark = false;

        class Puppet
        {
            public CharId id;
            public string key;
            public GameObject prefab;
            public Transform holder;
            public bool suppressed;
            public string anchorName;
            public CoroPoser poser;
            public bool doorShown, leaving; public Side doorSide;   // 29-12: llegada y salida andando en las puertas
        }

        /// <summary>Solo pruebas (AutoShot -dfmode coro): fuerza dónde se ve el Coro sin depender de la IA.</summary>
        public static string DebugCoroAnchor, DebugCoroRoom;
        public static bool DebugCoroDoor;
        public static int DebugCoroStage = -1;

        /// <summary>Fallo de percepción (PerceptionGlitches): este muñeco se pinta en PhantomRoom aunque no esté allí. La IA no se entera.</summary>
        public static CharId PhantomChar;
        public static string PhantomRoom;
        public bool HasAnchor(string room, CharId c) => anchors.ContainsKey("Anchor_" + room + "_" + Key(c));
        readonly Dictionary<string, Transform> camNodes = new Dictionary<string, Transform>();

        static readonly CharId[] All = { CharId.Locutor, CharId.Mascota, CharId.Coro };

        readonly Puppet[] puppets = new Puppet[3];
        readonly Dictionary<string, Transform> anchors = new Dictionary<string, Transform>();
        Transform officeEye;
        IAI subscribedAI;
        bool ready;

        public static string Key(CharId c) { return c.ToString().ToLowerInvariant(); }

        public GameObject ModelFor(CharId c)
        {
            switch (c)
            {
                case CharId.Locutor: return locutorModel;
                case CharId.Mascota: return mascotaModel;
                default: return coroModel;
            }
        }

        public float YawOffset(CharId c)
        {
            switch (c)
            {
                case CharId.Locutor: return locutorYawOffset;
                case CharId.Mascota: return mascotaYawOffset;
                default: return coroYawOffset;
            }
        }

        /// <summary>Oculta al personaje en el mundo (lo usa el Jumpscare mientras pone su copia delante de la cámara).</summary>
        public void SetSuppressed(CharId c, bool suppressed)
        {
            Puppet p = puppets[(int)c];
            if (p == null) return;
            p.suppressed = suppressed;
            Refresh();
        }

#if UNITY_EDITOR
        /// <summary>Solo editor: carga Assets/Characters/&lt;personaje&gt;.fbx.</summary>
        public static GameObject LoadModelInEditor(CharId c)
        {
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/" + Key(c) + ".fbx");
        }

        void Reset()
        {
            if (locutorModel == null) locutorModel = LoadModelInEditor(CharId.Locutor);
            if (mascotaModel == null) mascotaModel = LoadModelInEditor(CharId.Mascota);
            if (coroModel == null) coroModel = LoadModelInEditor(CharId.Coro);
        }
#endif

        // ------------------------------------------------------------------ Ciclo de vida

        void Start()
        {
            foreach (Transform a in StationFind.FindPrefix("Anchor_"))
                if (!anchors.ContainsKey(a.name)) anchors[a.name] = a;
            if (anchors.Count == 0) Debug.LogWarning("[Presenter] No hay ningún Anchor_* en la escena.");
            officeEye = StationFind.Find("OfficeCam");

            foreach (CharId c in All)
            {
                var p = new Puppet { id = c, key = Key(c), prefab = ModelFor(c) };
                puppets[(int)c] = p;
                var holder = new GameObject("Anim_" + p.key);
                holder.transform.SetParent(transform, false);
                p.holder = holder.transform;
                if (p.prefab != null)
                {
                    // Se instancia como hijo para conservar la rotación/escala propias del FBX.
                    GameObject model = Instantiate(p.prefab, p.holder, false);
                    model.name = p.key;
                    foreach (Collider col in model.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                    if (c == CharId.Coro)
                    {
                        CoroSpringBones.Setup(model);   // Coro v2: materiales y ropa con muelles
                        p.poser = model.AddComponent<CoroPoser>();
                    }
                }
                else
                {
                    Debug.LogWarning("[Presenter] Falta el modelo de '" + p.key + "' (asignar el campo en el inspector).");
                }
                holder.SetActive(false);
            }
            ready = true;
            Refresh();
        }

        void OnDestroy()
        {
            if (subscribedAI != null) subscribedAI.Moved -= OnMoved;
            subscribedAI = null;
        }

        void Update()
        {
            if (!ready) return;
            IAI ai = Night.AI;
            if (!ReferenceEquals(ai, subscribedAI))
            {
                if (subscribedAI != null) subscribedAI.Moved -= OnMoved;
                subscribedAI = ai;
                if (subscribedAI != null) subscribedAI.Moved += OnMoved;
            }
            Refresh();
        }

        void OnMoved(CharId c, string from, string to)
        {
            if (ready) Refresh();
        }

        // ------------------------------------------------------------------ Colocación

        void Refresh()
        {
            IAI ai = Night.AI;
            IOffice office = Night.Office;
            for (int i = 0; i < puppets.Length; i++)
            {
                Puppet p = puppets[i];
                if (p == null || p.holder == null) continue;

                string room = null;
                bool atDoor = false;
                Side side = Side.Left;
                if (ai != null && IsActive(ai, p.id))
                {
                    room = ai.RoomOf(p.id);
                    if (ai.AtDoor(p.id, Side.Left) || room == "puerta_izq") { atDoor = true; side = Side.Left; }
                    else if (ai.AtDoor(p.id, Side.Right) || room == "puerta_der") { atDoor = true; side = Side.Right; }
                }

                string anchorName = null;
                if (atDoor) anchorName = "Anchor_door_" + (side == Side.Left ? "left" : "right") + "_" + p.key;
                else if (!string.IsNullOrEmpty(room) && room != "oficina") anchorName = "Anchor_" + room + "_" + p.key;

                // El Coro en el archivo (CAM 2): fase 0 = tras el telón cerrado (no se ve), 1 = asomado en la abertura,
                // 2+ = fuera, delante del telón.
                int coroStage = -1;
                if (p.id == CharId.Coro && room == NightData.Archivo && !atDoor)
                {
                    var sys = ai as AISystem;
                    coroStage = sys != null ? sys.CoroVisualStage() : 1;
                    if (coroStage >= 2 && anchors.ContainsKey("Anchor_archivo_coro_out")) anchorName = "Anchor_archivo_coro_out";
                }
                if (PhantomRoom != null && p.id == PhantomChar) { room = PhantomRoom; atDoor = false; coroStage = -1; anchorName = "Anchor_" + room + "_" + p.key; }
                bool dbg = p.id == CharId.Coro && DebugCoroAnchor != null;
                if (dbg) { anchorName = DebugCoroAnchor; atDoor = DebugCoroDoor; room = DebugCoroRoom; coroStage = DebugCoroStage; }
                if (p.id == CharId.Coro) UpdateCurtain(coroStage);

                Transform anchor = null;
                if (anchorName != null) anchors.TryGetValue(anchorName, out anchor);

                bool visible = anchor != null && !p.suppressed && p.prefab != null && coroStage != 0;
                // Pasillo a oscuras: en la puerta no se ve nada hasta encender la luz.
                if (visible && atDoor && !showAtDoorWhenDark && !dbg) visible = office != null && office.LightOn(side);

                // Se va de la puerta con la luz encendida: se le ve marcharse antes de aparecer en otra sala.
                bool doorAnchor = p.anchorName != null && p.anchorName.StartsWith("Anchor_door_");
                if (p.doorShown && doorAnchor && anchorName != p.anchorName && room != "oficina" && !p.suppressed && !dbg)
                {
                    bool seen = p.holder.gameObject.activeSelf && office != null && office.LightOn(p.doorSide) && !office.CamerasUp;
                    if (!p.leaving && seen) { p.leaving = true; Marcha.IrseA(p.holder.gameObject, DoorHide(p.doorSide, p.holder.position)); }
                    if (p.leaving && seen) continue;
                }
                p.leaving = false;
                if (!atDoor || p.anchorName != anchorName) p.doorShown = false;

                if (visible)
                {
                    if (p.anchorName != anchorName)
                    {
                        Marcha.Parar(p.holder.gameObject);
                        p.anchorName = anchorName;
                        Place(p, anchor, atDoor, room);
                        // Asomado tras el telón: un paso hacia la abertura para que las cabezas salgan por ella.
                        if (p.id == CharId.Coro && coroStage == 1)
                            p.holder.position += p.holder.forward * 0.3f;
                    }
                }
                else if (anchor == null)
                {
                    p.anchorName = null;
                }
                if (visible && p.poser != null) PoseCoro(p.poser, atDoor, room, coroStage);
                if (p.holder.gameObject.activeSelf != visible) p.holder.gameObject.SetActive(visible);
                // La primera vez que la luz le pilla en la puerta está llegando: da los últimos pasos hasta el marco.
                if (visible && atDoor && !dbg && !p.doorShown)
                {
                    p.doorShown = true; p.doorSide = side;
                    // El Coro huye de la luz enseguida: se asoma más deprisa y desde más cerca.
                    bool coro = p.id == CharId.Coro;
                    Vector3 at = p.holder.position, hide = DoorHide(side, at);
                    Marcha.LlegarDesde(p.holder.gameObject, Vector3.MoveTowards(at, hide, coro ? 1.3f : 1.9f), 0f, coro ? 1.7f : 1f);
                }
            }
        }

        /// <summary>Rincón de la antesala que no se ve desde la silla (al lado del marco): de ahí vienen y ahí vuelven.</summary>
        Vector3 DoorHide(Side side, Vector3 at)
        {
            float s = Mathf.Sign(at.x - (officeEye != null ? officeEye.position.x : 0f));
            return new Vector3(s * 4.6f, at.y, 0.1f);
        }

        // ------------------------------------------------------------------ Telón del archivo
        // Los paños cuelgan de pivotes en su extremo exterior (Curtain_archivo_left/right): escalar en X los abre o cierra.
        // Se exportan entreabiertos (escala 1 = abertura por la que se asoma el Coro).
        Transform[] curtains;
        Vector3[] curtainBase;
        float curtainK = 1f;

        void UpdateCurtain(int coroStage)
        {
            if (curtains == null)
            {
                Transform l = StationFind.Find("Curtain_archivo_left"), r = StationFind.Find("Curtain_archivo_right");
                curtains = new[] { l, r };
                curtainBase = new[] { l != null ? l.localScale : Vector3.one, r != null ? r.localScale : Vector3.one };
            }
            // -1 (no está / no activo): cerrado · 0 cerrado · 1 entreabierto · 2+ abierto.
            // Medido en Unity: paños de 1,26 y 1,40 m con 0,51 m de abertura → ×1,22 la cierra del todo.
            float target = coroStage <= 0 ? 1.22f : coroStage == 1 ? 1f : 0.5f;
            curtainK = Mathf.MoveTowards(curtainK, target, Time.deltaTime * 0.8f);
            for (int i = 0; i < 2; i++)
            {
                if (curtains[i] == null) continue;
                Vector3 s = curtainBase[i];
                curtains[i].localScale = new Vector3(s.x * curtainK, s.y, s.z);
            }
        }

        /// <summary>Pose del Coro según dónde está y a quién mira (la cámara de su sala o, en la puerta, la oficina).</summary>
        void PoseCoro(CoroPoser poser, bool atDoor, string room, int coroStage)
        {
            CoroPoser.Pose pose;
            if (atDoor) pose = CoroPoser.Pose.Door;
            else if (room == NightData.Archivo) pose = coroStage >= 2 ? CoroPoser.Pose.Out : CoroPoser.Pose.Peek;
            else if (room == NightData.Generador) pose = CoroPoser.Pose.Hunch;
            else if (room == NightData.PasilloOeste) pose = CoroPoser.Pose.Corridor;
            else pose = CoroPoser.Pose.Idle;
            poser.pose = pose;
            poser.room = atDoor ? null : room;
            if (atDoor) poser.target = officeEye;
            else if (room != null)
            {
                if (!camNodes.TryGetValue(room, out Transform cam)) camNodes[room] = cam = StationFind.Find("CCTV_" + room);
                poser.target = cam;
            }
        }

        static bool IsActive(IAI ai, CharId c)
        {
            IReadOnlyList<CharId> act = ai.Active;
            if (act == null) return false;
            for (int i = 0; i < act.Count; i++) if (act[i] == c) return true;
            return false;
        }

        void Place(Puppet p, Transform anchor, bool atDoor, string room)
        {
            Vector3 pos = anchor.position;
            // En la puerta, siempre dentro de lo que se ve por el hueco: algunos sitios quedaban justo detrás del marco.
            if (atDoor && officeEye != null)
            {
                float dx = Mathf.Abs(pos.x - officeEye.position.x);
                pos.z = officeEye.position.z - dx * Mathf.Clamp((officeEye.position.z - pos.z) / Mathf.Max(0.1f, dx), p.id == CharId.Coro ? 0.29f : 0.24f, 0.47f);
            }
            Vector3 look = Vector3.zero;
            if (faceCamera)
            {
                Transform target = atDoor ? officeEye : StationFind.Find("CCTV_" + room);
                if (target != null) look = StationFind.Flat(target.position - pos);
            }
            if (look.sqrMagnitude < 1e-4f) look = StationFind.Flat(anchor.forward);
            if (look.sqrMagnitude < 1e-4f) look = Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(look.normalized, Vector3.up) * Quaternion.Euler(0f, YawOffset(p.id), 0f);
            p.holder.SetPositionAndRotation(pos, rot);
        }
    }
}

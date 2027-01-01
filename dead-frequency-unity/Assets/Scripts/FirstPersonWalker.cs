using UnityEngine;
using Input = DeadFrequency.Input;   // ratón/teclado reales, o los virtuales del probador

/// <summary>
/// Paseo en primera persona por la estación: WASD/flechas para andar, ratón para mirar, Mayús para correr,
/// Ctrl para agacharse, F para la linterna, Esc para soltar el ratón.
/// Movimiento con peso: aceleración y frenada, cabeceo con la forma de los pasos (sube y baja dos veces por
/// zancada y se mece de lado a lado), inclinación al moverse de lado o girar, pasos que suenan con cada pisada,
/// respiración al estar quieto y un golpe al aterrizar. La mano con la linterna (FirstPersonHands) va aparte.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonWalker : MonoBehaviour
{
    public float walkSpeed = 1.45f;
    public float runSpeed = 2.9f;
    public float crouchSpeed = 0.8f;
    public float mouseSensitivity = 2.2f;
    public float eyeHeight = 1.5f;
    public float crouchEyeHeight = 1.0f;
    public float gravity = 12f;
    public float accel = 7f, decel = 9f;

    [Header("Cabeceo al caminar")]
    public float bobAmount = 0.02f;       // subida y bajada por pisada (andando; corriendo, más). 04-12 (fran): era 0,035, muy brusco
    public float swayAmount = 0.012f;     // vaivén lateral por zancada (era 0,022)
    public float stepLength = 0.72f;      // metros por pisada

    Camera cam;
    Light flashlight;
    CharacterController cc;
    float pitch, yawVel, lookX, lookY;
    float vy;
    Vector3 vel;
    float stepPhase;                      // 1 = una pisada
    int lastStep;
    // Con el margen por defecto (0,08 m) el cuerpo ocupaba 1,76 m de pie y chocaba con el techo del conducto del sótano (1,70 libres).
    // El cuerpo se apoya a esa distancia del suelo, así que la cámara sube la diferencia y la vista queda a la misma altura.
    const float Skin = 0.025f, SkinLift = 0.08f - Skin;
    float eye, roll, landDip, landVel, baseFov, movingS;
    bool wasGrounded = true;
    AudioSource[] steps;                  // un altavoz por pie: con uno solo, el tono de cada paso cambiaba la cola del anterior

    /// <summary>Velocidad horizontal actual (m/s), para la mano de la linterna.</summary>
    public Vector3 Velocity => vel;
    public float StepPhase => stepPhase;
    public float Speed01 => Mathf.Clamp01(new Vector2(vel.x, vel.z).magnitude / runSpeed);
    public float YawRate => yawVel;
    /// <summary>0 = de pie, 1 = agachado del todo (para las piernas de FirstPersonBody).</summary>
    public float Crouch01 => Mathf.InverseLerp(eyeHeight, crouchEyeHeight, eye);
    /// <summary>Desplazamiento del cabeceo de la cámara (para que la mano lo compense y no bote).</summary>
    public Vector3 HeadBob { get; private set; }
    public Camera Cam => cam;
    public Light Flashlight => flashlight;
    /// <summary>False en el paseo de antes de la noche 1 (MikelPaseo): ni luz ni mano, y la F no hace nada.</summary>
    public bool HasFlashlight { get; private set; } = true;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        cc.height = 1.6f;
        cc.radius = 0.25f;
        cc.skinWidth = Skin;
        cc.stepOffset = 0.25f;
        cc.center = new Vector3(0, cc.height / 2f, 0);
        cam = GetComponentInChildren<Camera>();
        if (cam == null)
        {
            var go = new GameObject("Eye");
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;
        }
        cam.nearClipPlane = Mathf.Min(cam.nearClipPlane, 0.03f);   // la mano queda muy cerca de la cámara
        baseFov = cam.fieldOfView;
        eye = eyeHeight;
        cam.transform.localPosition = new Vector3(0, eyeHeight + SkinLift, 0);
        flashlight = cam.GetComponentInChildren<Light>();
        if (flashlight == null)
        {
            var l = new GameObject("Flashlight");
            l.transform.SetParent(cam.transform, false);
            l.transform.localPosition = new Vector3(0.15f, -0.12f, 0.1f);
            flashlight = DeadFrequency.DFLight.Add(l, LightType.Spot, 4.5f);   // intensidad heredada → candelas (HDRP); el paseo es oscuro
            // 29-12: más ancha y suave (era un círculo pequeño y quemado con todo lo demás negro)
            flashlight.spotAngle = 74f;
            flashlight.innerSpotAngle = 12f;
            flashlight.range = 20f;
            flashlight.color = new Color(1f, 0.93f, 0.8f);
            flashlight.shadows = LightShadows.Soft;
        }
        beamFull = flashlight.intensity;
        // lo que rebota de la linterna: un resplandor débil alrededor, para intuir la sala fuera del haz
        var sp = new GameObject("FlashlightSpill");
        sp.transform.SetParent(cam.transform, false);
        sp.transform.localPosition = new Vector3(0f, 0.1f, 0.35f);
        spill = DeadFrequency.DFLight.Add(sp, LightType.Point, 0.62f);
        spill.range = 9f; spill.color = new Color(1f, 0.9f, 0.76f); spill.shadows = LightShadows.None;
        spillFull = spill.intensity;
        steps = new AudioSource[2];
        for (int i = 0; i < 2; i++)
        {
            steps[i] = gameObject.AddComponent<AudioSource>();
            steps[i].playOnAwake = false; steps[i].spatialBlend = 0f; steps[i].panStereo = i == 0 ? -0.09f : 0.09f;
        }
        // ya cargadas: si no, la primera de cada una sonaba tarde
        foreach (var c in Resources.LoadAll<AudioClip>("Audio/sfx/pasos")) c.LoadAudioData();
        DeadFrequency.FirstPersonHands.Attach(this);
        if (DeadFrequency.MikelPaseo.SinLinterna(gameObject.scene))   // antes de la noche 1 todavía no la tiene
        {
            HasFlashlight = false;
            flashlight.enabled = false;
            // Los ojos hechos a la oscuridad: bultos y poco más, para no andar a ciegas. Sin niebla, que se vería una bola de luz.
            spillFull *= 2.2f; spill.range = 16f; spill.color = new Color(0.95f, 0.95f, 1f);
            spill.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>().affectsVolumetric = false;
            var h = GetComponent<DeadFrequency.FirstPersonHands>();
            if (h != null) h.Remove();
        }
    }

    /// <summary>1 = la linterna va bien; 0 = muerta (noche 8, cuando vienen a por Mikel).</summary>
    public float Fallo = 1f;
    Light spill; float beamFull, spillFull, beamGain = 1f;
    /// <summary>Como el ojo: si el haz da en algo muy cerca, baja para no quemarlo; el resplandor sigue a la linterna.</summary>
    void LateUpdate()
    {
        if (flashlight == null || spill == null) return;
        var c = cam.transform; float d = 6f;
        if (Physics.SphereCast(c.position, 0.12f, c.forward, out var hit, 6f, ~(1 << 2), QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(transform)) d = hit.distance;
        float want = Mathf.Lerp(0.1f, 1f, Mathf.Pow(Mathf.Clamp01(d / 3.6f), 1.6f));
        beamGain = Mathf.Lerp(beamGain, want, 1f - Mathf.Exp(-Time.deltaTime * 7f));
        flashlight.intensity = beamFull * beamGain * Fallo;
        spill.enabled = !HasFlashlight || flashlight.isActiveAndEnabled;
        spill.intensity = spillFull * Fallo * (HasFlashlight ? Mathf.Lerp(0.55f, 1f, beamGain) : beamGain);   // sin linterna, que una pared cercana no parezca alumbrada
    }

    void OnEnable()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (DeadFrequency.PauseMenu.Paused) return;   // en pausa ni se mira ni se anda
        float dt = Time.deltaTime;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        if (HasFlashlight && (Input.GetKeyDown(KeyCode.F) || botToggle))
        {
            botToggle = false;
            var hands = GetComponent<DeadFrequency.FirstPersonHands>();
            if (hands != null) hands.Toggle();               // baja/sube la mano con la linterna
            else flashlight.enabled = !flashlight.enabled;
        }

        // Ratón con un suavizado muy corto (quita el temblor sin notarse retraso).
        float mx = 0f, my = 0f;
        if (Cursor.lockState == CursorLockMode.Locked || Input.Virtual)
        {
            mx = Input.GetAxis("Mouse X") * mouseSensitivity;
            my = Input.GetAxis("Mouse Y") * mouseSensitivity;
        }
        if (bot) { mx = botLook.x * dt; my = botLook.y * dt; }
        float k = 1f - Mathf.Exp(-dt * 30f);
        lookX = Mathf.Lerp(lookX, mx, k);
        lookY = Mathf.Lerp(lookY, my, k);
        transform.Rotate(0, lookX, 0);
        yawVel = dt > 0f ? lookX / dt : 0f;
        pitch = Mathf.Clamp(pitch - lookY, -80f, 70f);   // hacia abajo hasta 70°: se ven las piernas sin asomarse a la cintura

        // Andar con peso: la velocidad va hacia la deseada con aceleración y frenada.
        bool crouch = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        bool run = !crouch && Input.GetKey(KeyCode.LeftShift) && Input.GetAxisRaw("Vertical") > 0f;
        var input = Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")), 1f);
        if (bot) { input = botMove; run = botRun; crouch = false; }
        // 29-12: bajo un techo bajo no se puede poner de pie (antes la cabeza atravesaba tuberías y mesas).
        if (!crouch && cc.height < 1.58f && Physics.SphereCast(transform.position + Vector3.up * (cc.height - cc.radius), cc.radius * 0.95f,
                Vector3.up, out _, 1.62f - cc.height, ~0, QueryTriggerInteraction.Ignore)) { crouch = true; run = false; }
        float speed = crouch ? crouchSpeed : run ? runSpeed : walkSpeed;
        if (input.z < 0f) speed *= 0.75f;                        // hacia atrás, más despacio
        Vector3 want = transform.TransformDirection(input) * speed;
        Vector3 flat = new Vector3(vel.x, 0f, vel.z);
        flat = Vector3.MoveTowards(flat, want, (want.sqrMagnitude > flat.sqrMagnitude ? accel : decel) * speed * dt + 0.01f);
        if (!cc.isGrounded) flat = Vector3.Lerp(new Vector3(vel.x, 0f, vel.z), flat, 0.2f);   // en el aire casi no se controla
        vel = flat;

        bool grounded = cc.isGrounded;
        if (grounded) { if (!wasGrounded && vy < -3f) { landVel = vy * 0.012f; PlayStep(1.2f, true); } vy = -1f; }
        else vy -= gravity * dt;
        cc.Move(new Vector3(vel.x, vy, vel.z) * dt);
        wasGrounded = grounded;

        // Agacharse (con transición) y altura de la cápsula.
        eye = Mathf.Lerp(eye, crouch ? crouchEyeHeight : eyeHeight, 1f - Mathf.Exp(-dt * 8f));
        float h = Mathf.Lerp(1.6f, 1.15f, Mathf.InverseLerp(eyeHeight, crouchEyeHeight, eye));
        if (!Mathf.Approximately(cc.height, h)) { cc.height = h; cc.center = new Vector3(0, h / 2f, 0); }

        // Pisadas: la fase avanza con la distancia recorrida; cada pisada suena.
        float hs = new Vector2(vel.x, vel.z).magnitude;
        float moving = grounded ? Mathf.Clamp01(hs / walkSpeed) : 0f;
        stepPhase += hs * dt / stepLength * (grounded ? 1f : 0f);
        // 30-12: suena a media fase, cuando la cabeza está más baja (el pie acaba de apoyar); antes sonaba arriba del todo.
        int step = Mathf.FloorToInt(stepPhase + 0.5f);
        sinceStep += dt;
        if (step != lastStep) { lastStep = step; if (hs > 0.4f) PlayStep(run ? 1f : crouch ? 0.35f : Mathf.Lerp(0.5f, 0.7f, moving), run && hs > walkSpeed); }
        // Al pararse, el otro pie se junta: un apoyo flojo.
        if (hs > 0.9f) walked = true;
        else if (walked && hs < 0.25f && grounded) { walked = false; if (sinceStep > 0.22f) PlayStep(crouch ? 0.14f : 0.26f); }

        // Cabeceo: dos subidas por zancada (|sin|) y un vaivén lateral por zancada; corriendo, más marcado.
        // 04-12 (fran: «que el movimiento de la cámara no sea tan bruto al caminar»): la curva |sin| hacía un pico seco
        // en cada pisada; ahora es sin² (sube y baja redondo), con menos amplitud, y la cantidad de cabeceo entra y
        // sale suave al arrancar y al parar.
        movingS = Mathf.Lerp(movingS, moving, 1f - Mathf.Exp(-dt * 5f));
        float amp = Mathf.Lerp(1f, 1.5f, Mathf.InverseLerp(walkSpeed, runSpeed, hs)) * (crouch ? 0.6f : 1f);
        float ph = stepPhase * Mathf.PI;
        float s2 = Mathf.Sin(ph); s2 *= s2;
        float bobY = -s2 * bobAmount * amp * movingS;
        float bobX = Mathf.Sin(ph) * swayAmount * amp * movingS;

        // Respiración al estar quieto.
        float idle = 1f - moving;
        float breath = Mathf.Sin(Time.time * 1.6f) * 0.004f * idle;

        // Aterrizaje: un muelle que hunde la vista y vuelve.
        // 29-12: en pasos cortos. Con el juego a tirones (menos de ~6 fps) el muelle se disparaba, la cámara se iba al
        // infinito y la pantalla se quedaba en negro para siempre (le pasó a fran camino del archivo). Prueba: -dfpausa.
        for (float left = Mathf.Min(dt, 0.5f); left > 1e-5f; left -= 0.02f)
        {
            float h1 = Mathf.Min(left, 0.02f);
            landVel += (-landDip * 90f - landVel * 12f) * h1;
            landDip += landVel * h1;
        }

        // Inclinación: hacia el lado al que te mueves y un poco al girar rápido.
        float side = Vector3.Dot(vel, transform.right);
        float rollWant = -side * 1.2f - Mathf.Clamp(yawVel * 0.004f, -2f, 2f) + Mathf.Sin(ph) * 0.3f * movingS;
        roll = Mathf.Lerp(roll, rollWant, 1f - Mathf.Exp(-dt * 6f));

        HeadBob = new Vector3(bobX, bobY + landDip, 0f);
        cam.transform.localPosition = new Vector3(bobX, eye + SkinLift + bobY + breath + landDip, 0);
        cam.transform.localEulerAngles = new Vector3(pitch + s2 * 0.25f * movingS, 0, roll);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov + (run && hs > walkSpeed ? 4f : 0f), 1f - Mathf.Exp(-dt * 4f));
    }

    // ---- Prueba: -dfrecorrido <carpeta> anda solo (recto, giros, carrera, parada) y graba frames/ a 30 fps; luego sale.
    bool bot, botRun, botToggle;
    int botFrame;
    readonly System.Text.StringBuilder botSounds = new System.Text.StringBuilder();
    Vector3 botMove;
    Vector2 botLook;

    /// <summary>Solo pruebas: lo deja quieto en un sitio, con los ojos en «ojo» y mirando a «mira»; el ratón de verdad ya no lo mueve.</summary>
    internal void Posa(Vector3 ojo, Vector3 mira)
    {
        bot = true; botMove = Vector3.zero; botLook = Vector2.zero; vel = Vector3.zero; vy = 0f; lookX = lookY = 0f; cc.enabled = false; var d = mira - ojo;
        transform.SetPositionAndRotation(ojo - Vector3.up * (eyeHeight + SkinLift), Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f)); pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; cc.enabled = true;
    }

    void OnDestroy() => DeadFrequency.DFBrightness.ExtraEV = 0f;

    System.Collections.IEnumerator Start()
    {
        // Estación abandonada: todo el paseo más oscuro (el archivo de la noche 3 baja más por su cuenta). Se suma a
        // DFBrightness.NightEV (−1): en total −1,6 EV, con la luz indirecta reducida.
        DeadFrequency.DFBrightness.ExtraEV = -0.6f;
        var a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, "-dfrecorrido");
        if (i < 0 || i + 1 >= a.Length) yield break;
        string dir = System.IO.Path.Combine(a[i + 1], "frames");
        bool perf = System.Array.IndexOf(a, "-dfperf") >= 0;    // solo medir fps (sin grabar fotogramas)
        System.IO.Directory.CreateDirectory(dir);
        bot = true;
        if (perf) { yield return PerfWalk(a[i + 1]); yield break; }
        Time.captureFramerate = 30;
        // (segundos, avance, lado, giro º/s, mirar arriba º/s, correr)
        var plan = new (float t, float fwd, float side, float yaw, float look, bool run)[]
        {
            (1.0f, 0f, 0f, 0f, 0f, false), (1.4f, 0f, 0f, 120f, 0f, false), (3.0f, 1f, 0f, 0f, 0f, false), (1.5f, 1f, 0f, 45f, 0f, false),
            (1.5f, 0f, 1f, 0f, 0f, false), (2.5f, 1f, 0f, -30f, -6f, true), (1.5f, 0f, 0f, 60f, 4f, false), (1.5f, 0f, 0f, 0f, -40f, false), (2.5f, 1f, 0f, 0f, 0f, false), (1.5f, 0f, 0f, 0f, 40f, false), (2.5f, 1f, 0f, 0f, 0f, false), (1.0f, 0f, 0f, 0f, 0f, false),
        };
        // Al final, quieto: apagar la linterna (baja la mano) y volver a encenderla (la sube).
        var withToggles = new System.Collections.Generic.List<(float t, float fwd, float side, float yaw, float look, bool run)>(plan);
        withToggles.Add((0.01f, 0f, 0f, 0f, 0f, false)); withToggles.Add((1.6f, 0f, 0f, 0f, 0f, false));
        withToggles.Add((0.01f, 0f, 0f, 0f, 0f, false)); withToggles.Add((1.8f, 0f, 0f, 0f, 0f, false));
        int n = 0, seg = 0;
        foreach (var s in withToggles)
        {
            if (seg >= plan.Length && s.t < 0.02f) botToggle = true;   // los tramos de 0,01 s marcan el clic de la linterna
            seg++;
            for (float t = 0f; t < s.t; t += 1f / 30f)
            {
                botMove = new Vector3(s.side, 0f, s.fwd); botRun = s.run; botLook = new Vector2(s.yaw, s.look);
                yield return new WaitForEndOfFrame();
                var tex = DeadFrequency.DFFpsLog.ShotTex();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "f" + n.ToString("0000") + ".jpg"), tex.EncodeToJPG(88));
                Destroy(tex);
                n++; botFrame = n;
            }
        }
        System.IO.File.WriteAllText(System.IO.Path.Combine(a[i + 1], "sonidos.txt"), botSounds.ToString());
        Time.captureFramerate = 0;
        Application.Quit();
    }

    int lastClip = -1, lastClip2 = -1, foot;
    float sinceStep; bool walked;

    /// <summary>-dfrecorrido &lt;dir&gt; -dfperf: el mismo paseo en tiempo real, midiendo fps (media y peor 5 %) → fps.txt.</summary>
    System.Collections.IEnumerator PerfWalk(string outDir)
    {
        Application.targetFrameRate = -1;
        yield return new WaitForSecondsRealtime(2f);
        var ft = new System.Collections.Generic.List<float>();
        var plan = new (float t, float fwd, float yaw)[] { (4f, 1f, 0f), (3f, 0f, 60f), (4f, 1f, -25f), (3f, 0.5f, 90f), (4f, 1f, 0f) };
        foreach (var s in plan)
        {
            for (float t = 0f; t < s.t; t += Time.unscaledDeltaTime)
            {
                botMove = new Vector3(0f, 0f, s.fwd); botRun = false; botLook = new Vector2(s.yaw, 0f);
                ft.Add(Time.unscaledDeltaTime * 1000f);
                yield return null;
            }
        }
        ft.Sort();
        float avg = 0f; foreach (float x in ft) avg += x; avg /= ft.Count;
        float p95 = ft[(int)(ft.Count * 0.95f)];
        System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "fps.txt"),
            $"paseo: {1000f / avg:F0} fps de media ({avg:F1} ms), peor 5 % {p95:F1} ms ({1000f / p95:F0} fps)\n");
        Application.Quit();
    }

    /// <summary>Pisada (sfx/pasos, hechas con herramientas/sonido/pasos.py): talón, pie que rueda y punta, según el suelo. Corriendo
    /// hay otro juego de muestras, más juntas. No repite ninguna de las dos últimas y alterna el pie.</summary>
    void PlayStep(float vol, bool running = false)
    {
        sinceStep = 0f;
        string kind = "tile";
        if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out RaycastHit h, 1f, ~0, QueryTriggerInteraction.Ignore))
        {
            var r = h.collider.GetComponent<Renderer>();
            kind = FloorKind(h.collider.name, r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "");
        }
        int n = running ? 6 : 9, i;
        do i = Random.Range(0, n); while (i == lastClip || i == lastClip2);
        lastClip2 = lastClip; lastClip = i;
        string id = kind + (running ? "_r" : "_") + i;
        AudioClip c = DeadFrequency.Night.Clip("sfx/pasos/" + id);
        if (c == null) return;
        foot ^= 1;
        var s = steps[foot];
        float v = vol * 0.32f * Random.Range(0.8f, 1.05f) * (foot == 0 ? 1f : 0.93f);   // bajos: lo pidió el usuario
        s.pitch = Random.Range(0.95f, 1.05f);
        s.PlayOneShot(c, v);
        if (bot) botSounds.Append(botFrame).Append(";sfx/pasos/").Append(id).Append(';').Append(v.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
    }

    /// <summary>A qué suena un suelo por el nombre de su material (o del objeto): "carpet", "wood" o "tile".</summary>
    public static string FloorKind(string obj, string mat)
    {
        string m = (mat + " " + obj).ToLowerInvariant();
        foreach (var k in new[] { "moqueta", "carpet", "alfombra", "rug", "felpudo" }) if (m.Contains(k)) return "carpet";
        foreach (var k in new[] { "madera", "wood", "parquet", "tarima", "escenario" }) if (m.Contains(k)) return "wood";
        return "tile";
    }
}

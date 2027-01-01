# La etiqueta «KILOHERCIO» colgada de la llave con su arandela, movida con físicas (fran, 01-01-2027: «que cuelgue y se balancee de forma natural»).
# Dos piezas rígidas enganchadas: arandela (pasa por la anilla de la llave) y cartón (pasa por la arandela). Gravedad, aire, roce y choque con cajas.
def etiqueta(ancla, n0, n1, pos0, eje0, acero, oscuro, cajas=(), cara=None, mano_=None, pasos=24, reposo=1.2):      # ancla(n): punto de la anilla en el fotograma n (admite decimales); eje0: de la llave hacia la etiqueta; cara(n): hacia dónde mira el cartón cuando cuelga quieto (lo manda la anilla); mano_(n): puntos de la mano, que empujan el cartón por detrás
    RA, W, H, AG = .010, .058, .034, .023; car = material('i_ett', (.72, .58, .36), .8, grime=.3, ao=False)
    ar = empty('ll_ar_e', (0, 0, 0)); torus('ll_ar', RA, .0007, (0, 0, 0), acero, parent=ar, seg=40)
    et = empty('ll_et_e', (0, 0, 0)); box('ll_et', (W, H, .0006), (0, 0, 0), car, parent=et); text('ll_tx', 'KILOHERCIO', (-.0035, 0, .0004), .0078, oscuro, rot=(0, 0, 0), extrude=.0001, parent=et); text('ll_tx', 'KILOHERCIO', (-.0035, 0, -.0004), .0078, oscuro, rot=(radians(180), 0, 0), extrude=.0001, parent=et); [torus('ll_oj', .0023, .0005, (AG, 0, z), acero, parent=et, seg=18) for z in (-.0003, .0003)]
    for z in (-.00035, .00035): cyl('ll_ag', .0021, .0002, (AG, 0, z), oscuro, parent=et)
    # puntos de cada pieza: arandela (ancla, enganche, dos lados) y cartón (agujero, esquinas y medios)
    Pa = np.array([(RA, 0, 0), (-RA, 0, 0), (0, RA, 0), (0, -RA, 0)]); Pe = np.array([(AG, 0, 0), (W/2, H/2, 0), (W/2, -H/2, 0), (-W/2, H/2, 0), (-W/2, -H/2, 0), (0, H/2, 0), (0, -H/2, 0), (-W/2, 0, 0)]); ra, re = .0007, .0004
    def encaja(P, X):
        c0, c = P.mean(0), X.mean(0); U, _, Vt = np.linalg.svd((X - c).T @ (P - c0)); R = U @ np.diag((1, 1, np.sign(np.linalg.det(U @ Vt)))) @ Vt; return R, c - R @ c0
    x0 = -np.array(V(*eje0).normalized()); z0 = np.array((0, 0, 1.)); z0 = z0 - x0 * x0.dot(z0); z0 /= np.linalg.norm(z0); y0 = np.cross(z0, x0); R0_ = np.array((x0, y0, z0)).T; inc = np.array(Matrix.Rotation(radians(32), 3, 'X'))
    p0 = np.array(pos0); A = (R0_ @ inc @ (Pa - Pa[0]).T).T + p0; B = (R0_ @ (Pe - Pe[0]).T).T + A[1]; A_, B_ = A.copy(), B.copy(); dt = 1 / FPS / pasos; g = np.array((0, 0, -9.81)); aire = np.exp(-2.2 * dt)
    def choca(X, X_, r):
        for lo, hi in cajas:
            lo_, hi_ = np.array(lo) - r, np.array(hi) + r; den = np.minimum(X - lo_, hi_ - X)
            for i in np.nonzero((den > 0).all(1))[0]:
                k = int(np.argmin(den[i])); X[i, k] = lo_[k] if X[i, k] - lo_[k] < hi_[k] - X[i, k] else hi_[k]; v = X[i] - X_[i]; v[k] = 0; X_[i] += v * .35      # roce
    def paso(a, n):
        nonlocal A, B, A_, B_
        va, vb = (A - A_) * aire, (B - B_) * aire; A_, B_ = A.copy(), B.copy(); A = A + va + g * dt * dt; B = B + vb + g * dt * dt
        for _ in range(10):
            A[0] = a; m = (A[1] * .25 + B[0] * .75); A[1] = m; B[0] = m
            choca(A, A_, ra); choca(B, B_, re); R, t = encaja(Pa, A); A = (R @ Pa.T).T + t; R, t = encaja(Pe, B); B = (R @ Pe.T).T + t
        if mano_ is not None:
            Re, t = encaja(Pe, B); q = (mano_(n) - t) @ Re; den = (np.abs(q[:, 0]) < W/2 + .001) & (np.abs(q[:, 1]) < H/2 + .001) & (q[:, 2] > -.0014) & (q[:, 2] < .014) & (q[:, 0] < AG - .006)
            if den.any():
                q = q[den]; f_ = min(.012, ((q[:, 2] + .0014) / (AG - q[:, 0])).max()); B = B + Re[:, 2] * (f_ * np.linalg.norm(Pe - Pe[0], axis=1))[:, None]; R, t = encaja(Pe, B); B = (R @ Pe.T).T + t
                B_ = B_ + Re[:, 2] * (f_ * .8 * np.linalg.norm(Pe - Pe[0], axis=1))[:, None]      # el empujón casi no da velocidad: el dedo acompaña, no golpea
        baja = (A[0] - A[1])[2] / (2 * RA)      # colgando, el cartón va atravesado en la arandela
        if baja > .35:
            Re, _ = encaja(Pe, B); ej = (A[1] - A[0]) / (2 * RA); ne = Re[:, 2] - ej * ej.dot(Re[:, 2]); ld = (A[2] - A[3]) / (2 * RA); ne = ne * (1 if ne.dot(ld) >= 0 else -1); d = (ne - ld) * RA * .006 * baja; A[2] += d; A[3] -= d
            if cara:      # el cartón no gira suelto: la arandela roza en la anilla y lo devuelve poco a poco a su cara
                c = B.mean(0); u = ej; w = np.cross(u, B - c); I = (w * w).sum() + 1e-12; giro = (((B - B_) - (B - B_).mean(0)) * w).sum() / I; no = Re[:, 2] - u * u.dot(Re[:, 2]); k = np.array(cara(n)); k = k - u * u.dot(k); er = np.arctan2(u.dot(np.cross(no, k)), no.dot(k)); dg = baja * ((8.5 * dt) ** 2 * er - giro * 3.2 * dt); B = B + w * dg
    for _ in range(int(reposo * FPS * pasos)): paso(np.array(ancla(n0)), n0)
    A_, B_ = A.copy(), B.copy(); peor = 0
    for n in range(n0, n1 + 1):
        if n > n0:
            for k in range(1, pasos + 1): paso(np.array(ancla(n - 1 + k / pasos)), n - 1 + k / pasos)
        peor = max(peor, np.linalg.norm(A[0] - np.array(ancla(n))), np.linalg.norm(A[1] - B[0]))
        for o, P, X in ((ar, Pa, A), (et, Pe, B)):
            R, t = encaja(P, X); q = Matrix(R.tolist()).to_quaternion(); a_ = o.get('_q'); o.rotation_mode = 'QUATERNION'
            if a_ is not None and q.dot(Quaternion(a_)) < 0: q.negate()
            o['_q'] = list(q); clave(o, 'location', n, V(*t)); clave(o, 'rotation_quaternion', n, q)
    print('INFO etiqueta', n0, n1, 'holgura peor mm', round(peor * 1000, 2)); return ar, et

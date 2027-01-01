# Noche 2, primer plano: 1981. Irene friega los platos junto a la ventana, de espaldas; la mira su hermano pequeño, escondido tras la mesa.
PLANOS = [('A', 0, 6)]
corre('noches_cocina.py'); de_dia((1, .66, .36), (1, .56, .26), 170, 0, 30); de('cielo')[0].scale = (3, 1, 3); noche.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 1.4
fuera('calend', 'calend_t', 'c_mes', 'c_d', 'c_22'); QUITA = {x.name for o in bpy.data.objects if o.name.startswith(('cassette_player', 'tel')) and o.type == 'EMPTY' for x in [o, *o.children_recursive]}; [bpy.data.objects.remove(bpy.data.objects[n_], do_unlink=True) for n_ in QUITA]; fuera('cable_colgado')
# fregadero, grifo y platos limpios
FX, FY, FZ = VX, Y1 - .29, .88; hu = box('hu', (.50, .36, .4), (FX, FY, .80), negro); cut(de('encimera')[0], hu); hu2 = box('hu2', (.50, .36, .4), (FX, FY, .80), negro); cut(de('mueble')[0], hu2)
for sz, lc in (((.50, .36, .006), (0, 0, -.17)), ((.006, .36, .18), (-.25, 0, -.085)), ((.006, .36, .18), (.25, 0, -.085)), ((.50, .006, .18), (0, -.18, -.085)), ((.50, .006, .18), (0, .18, -.085))): box('pila', sz, tuple(V(FX, FY, FZ) + V(*lc)), acero)
for sz, lc in (((.55, .025, .006), (0, -.19, .003)), ((.55, .025, .006), (0, .19, .003)), ((.025, .40, .006), (-.262, 0, .003)), ((.025, .40, .006), (.262, 0, .003))): box('pila_b', sz, tuple(V(FX, FY, FZ) + V(*lc)), acero, bevel=.002)
tubo('grifo', [(FX, FY + .215, FZ)] + [(FX, FY + .215 - .10 * (1 - cos(k * pi / 10)), FZ + .20 + .10 * mt.sin(k * pi / 10)) for k in range(11)] + [(FX, FY + .015, FZ + .165)], .010, acero)
agua = bpy.data.materials.new('n_chorro'); agua.use_nodes = True; b_ = agua.node_tree.nodes['Principled BSDF']; b_.inputs['Base Color'].default_value = (.8, .88, .92, 1); b_.inputs['Roughness'].default_value = .08; b_.inputs['Alpha'].default_value = .45; rod('chorro', (FX, FY + .015, FZ + .165), (FX, FY + .015, FZ - .17), .0045, agua)
for i in range(4):      # escurriendo, de canto
    o = torno('limpio', [(.07, 0), (.075, .003), (.085, .016), (.135, .026), (.137, .029), (.082, .021), (.07, .008), (.001, .007)], loza, (FX + .40 + i * .032, FY + .03, FZ + .14)); o.rotation_mode = 'XYZ'; o.rotation_euler = (0, radians(80), 0)
box('escurre', (.20, .30, .012), (FX + .45, FY + .02, FZ + .006), acero, bevel=.004)
# Irene
GLB_MADRE = r'D:\Juego de cloud\meshy_modelos\intro\irene_esqueleto.glb'; KB = 1.08; SC_M = 1.0; IR = MadreMeshy(); ESC = .90
IR.mat_puno = material('i_punoi', (.42, .20, .045), .85, grime=.05, ao=False); piel_ = _mano_base()['lana']; P_PL, P_SU = PINZA(.006), SUELTA_()
IR.manos['R'] = hacer_mano('mi_der', {'suelta': P_SU}, corte=-.014, mat=piel_, escala=ESC); IR.manos['L'] = hacer_mano('mi_izq', {'plato': P_PL}, izquierda=True, corte=-.014, mat=piel_, escala=ESC); [IR.puno(o) for o in IR.manos.values()]
pf = empty('p_friega', (0, 0, 0)); torno('p_f', [(.07, 0), (.075, .003), (.085, .016), (.135, .026), (.137, .029), (.082, .021), (.07, .008), (.001, .007)], loza, (0, 0, 0), parent=pf); torus('p_ff', .1345, .0018, (0, 0, .0288), filo, parent=pf); estropajo = ell('estropajo', (.034, .024, .013), (0, 0, 0), material('n_estr', (.25, .42, .12), .95, grime=.2, ao=False, bump=.8, bscale=300)); pf.rotation_mode = estropajo.rotation_mode = 'QUATERNION'
CP = V(FX - .01, FY - .06, 1.045); Rp0 = Matrix.Rotation(radians(48), 3, 'X') @ Matrix.Rotation(radians(6), 3, 'Y')      # el plato, inclinado hacia ella
IR.corta()
for n in range(1, TOTAL + 1):
    t = (n - 1) / FPS; c = CP + V(.006 * mt.sin(t * 1.9), .004 * mt.sin(t * 2.3), .006 * mt.sin(t * 2.0 + 1)); Rp = Matrix.Rotation(.05 * mt.sin(t * 1.5), 3, 'Y') @ Rp0; w = t * 5.2; e_ = c + Rp @ V(.050 * cos(w), .042 * mt.sin(w), .034)
    clave(pf, 'location', n, c); clave(pf, 'rotation_quaternion', n, Rp.to_quaternion()); clave(estropajo, 'location', n, e_); clave(estropajo, 'rotation_quaternion', n, Rp.to_quaternion())
    def izq(s): g = c + Rp @ V(-.128, 0, .0268); R_ = Rp @ RFS((.80, .20, -.50), (0, 0, 1)); R_ = R_ @ Matrix.Rotation(radians(180), 3, 'X') if False else R_; return g - R_ @ V(*IR.manos['L']['centros']['plato']), R_
    def der(s): R_ = Rp @ base_mano((-.72, .52, -.30), (-.1, 0, -1)); return e_ + Rp @ V(0, 0, .018) - R_ @ V(.105 * ESC, .004, 0), R_
    IR.cuadro(n, t, (FX + .02 + .012 * mt.sin(t * 1.55), FY - .47), 180 + 2 * mt.sin(t * 1.55 + .5), 0, 9, (13 + 2 * mt.sin(t * 1.3), 6 * mt.sin(t * .78) - 7 * sm((t - 3.6) / 1.8), 3.5 * mt.sin(t * 1.55)), {'R': 2 + 1.5 * mt.sin(w), 'L': 2}, {'R': der, 'L': izq}, {'R': (.75, .45, -.5), 'L': (.75, .45, -.5)})
print('INFO largos', IR.largos[:4], len(IR.largos)); VAHO = [bpy.data.objects.remove(v_, do_unlink=True) for v_ in VAHO]
camara('A', [(0, (-.42, -.42, .92)), (6, (-.52, -.22, .97))], [(0, (-1.02, 1.6, 1.195)), (6, (-1.08, 1.6, 1.215))], 35, [(0, (-.5, .3, .8)), (1.5, (VX, FY - .47, 1.2)), (6, (VX, FY - .47, 1.2))], f=2.2)
EXPO = {'A': .3}

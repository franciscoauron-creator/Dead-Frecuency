# Lo que se ve detrás de la madre en el plano de la puerta (G): la pared del fondo de la cocina, con aparador y platos colgados, y el pasillo con friso, percha y cuadro.
antes_ = set(bpy.data.objects); YS = Y0
box('gx_zoc', (4.6, .02, 1.1), (0, YS + .01, .55), azulejo); box('gx_lis', (4.6, .03, .035), (0, YS + .015, 1.115), madera)
# aparador con dos puertas, cajones y encimera
ax, ay = PX - .02, YS + .02 + .19; box('gx_ap', (1.16, .38, .80), (ax, ay, .47), madera, bevel=.006); box('gx_ap', (1.22, .42, .035), (ax, ay, .888), madera_v, bevel=.008); box('gx_ap', (1.10, .34, .07), (ax, ay, .035), oscuro)
for d in (-1, 1):
    box('gx_ap', (.54, .018, .50), (ax + d * .283, ay + .198, .36), madera_v, bevel=.005); box('gx_ap', (.42, .012, .38), (ax + d * .283, ay + .209, .36), madera, bevel=.008); box('gx_ap', (.54, .018, .17), (ax + d * .283, ay + .198, .735), madera_v, bevel=.005)
    ell('gx_ti', (.013, .013, .013), (ax + d * .06, ay + .220, .40), laton, seg=16); ell('gx_ti', (.013, .013, .013), (ax + d * .283, ay + .218, .735), laton, seg=16)
# encima: tapete, sopera y dos vasos
box('gx_tap', (.62, .30, .003), (ax, ay, .907), pbr('i_tapete', 'rough_linen', scale=5, tint=(.95, .92, .84), val=1.2), bevel=.001)
torno('gx_sop', [(.001, 0), (.055, 0), (.058, .012), (.045, .022), (.085, .055), (.105, .095), (.104, .118), (.098, .122), (.080, .146), (.045, .163), (.014, .168), (.010, .176), (.017, .186), (.012, .197), (.001, .199)], loza, (ax, ay, .909)); torus('gx_sop', .1045, .0022, (ax, ay, 1.022), filo); [torus('gx_sop', .017, .005, (ax + d * .112, ay, 1.010), loza, rot=(radians(90), 0, 0), seg=20) for d in (-1, 1)]
# platos colgados, como los de la mesa
for i, (dx, z, k) in enumerate(((-.52, 1.70, .82), (-.27, 1.93, .92), (0, 2.03, 1.06), (.27, 1.93, .92), (.52, 1.70, .82))):
    e = empty('gx_pl', (ax + dx, YS + .006, z), (radians(-90), 0, 0)); e.scale = (k, k, k); torno('gx_plato', [(.07, 0), (.075, .003), (.085, .016), (.135, .026), (.137, .029), (.082, .021), (.07, .008), (.001, .007)], loza, (0, 0, 0), parent=e); torus('gx_plato', .1345, .0022, (0, 0, .0288), filo, parent=e); torus('gx_plato', .060, .0016, (0, 0, .0085), filo, parent=e)
# pasillo: friso de madera a los dos lados, percha con el paraguas y un paisaje del valle
for d in (-1, 1):
    xm = PX + d * .67; box('gx_fr', (.014, 4.0, .92), (xm - d * .007, Y1 + 2.16, .50), madera_v); box('gx_fr', (.030, 4.0, .035), (xm - d * .015, Y1 + 2.16, .975), madera, bevel=.005); box('gx_fr', (.022, 4.0, .10), (xm - d * .011, Y1 + 2.16, .05), madera, bevel=.004)
    for i in range(20): box('gx_fr', (.004, .006, .86), (xm - d * .0145, Y1 + .28 + i * .2, .51), oscuro)
xl = PX - .67; box('gx_mar', (.020, .40, .30), (xl + .010, Y1 + .62, 1.58), madera, bevel=.006); cua = hoja('gx_mar', .33, .23, imagen('i_cuadro', 'paisaje.png'), 2, 2, 0); cua.location = (xl + .0245, Y1 + .62, 1.58); cua.rotation_euler = (radians(90), 0, radians(90)); box('gx_mar', (.012, .36, .26), (xl + .014, Y1 + .62, 1.58), oscuro)
xr = PX + .67; box('gx_per', (.020, .56, .09), (xr - .010, Y1 + .72, 1.66), madera, bevel=.006)
for i in range(4): yy = Y1 + .51 + i * .14; rod('gx_gan', (xr - .020, yy, 1.655), (xr - .062, yy, 1.665), .0055, laton); ell('gx_gan', (.011, .011, .011), (xr - .064, yy, 1.667), laton, seg=14)
torus('gx_par', .032, .0065, (xr - .052, Y1 + .65, 1.640), madera, seg=24); rod('gx_par', (xr - .052, Y1 + .65, 1.61), (xr - .052, Y1 + .65, 1.00), .006, acero); torno('gx_par', [(.004, 0), (.016, .06), (.026, .22), (.031, .42), (.020, .54), (.008, .56)], negro, (xr - .052, Y1 + .65, 1.02), seg=20)
PUERTA_ = [o for o in bpy.data.objects if o not in antes_]

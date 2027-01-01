# Final «El fémur», sin voz: tres platos, la cena, suena el teléfono y lo coge ella. Escucha, y se vuelve a mirar a Mikel, que está sentado delante.
PLANOS = [('A', 0, 4.6), ('D', 4.6, 13)]
corre('noches_cocina.py'); fuera('vaho2'); pon_madre(); CORTE = fr('D', 0)
trozo('A', ("fr('A', 8) + 1", 'CORTE'))
INI['D'] = 2.7      # el plano D de la película empieza antes del corte: ella entra enseguida
trozo('D', ("range(fr('D', 0), fr('D', 11) + 1)", 'range(CORTE, TOTAL + 1)'), ('(9.2, (1.22, 1.41)), (10.3, (1.14, 1.33))', '(10.3, (1.20, 1.38))'), ('(8.9, 188), (10.2, 207)', '(7.4, 188), (8.9, 252), (10.3, 256)'), ('(8.0, (10, 2, 9)), (8.35, (-3, -4, 4)), (9.2, (-2, -4, 2)), (10.0, (12, -8, 0)), (11, (15, -10, 0))', '(7.4, (4, 10, 7)), (8.3, (-1, 46, 3)), (9.2, (1, 58, 2)), (10.3, (2, 58, 2))'),
    ('(9.1, oreja), (10.35, tiende)', '(11, oreja)'), ('(9.2, regazo), (10.3, COLG)', '(11, regazo)'), ("[(0, (-.30, -1.0, 1.24)), (11, (-.02, -.62, 1.28))], [(0, (.62, 1.9, 1.16)), (11, (.84, 1.9, 1.28))]", "[(0, (-.30, -1.0, 1.24)), (10.3, (.10, -.45, 1.34))], [(0, (.62, 1.9, 1.16)), (6, (.86, 1.9, 1.26)), (10.3, (1.06, 1.5, 1.40))]"))
next(m for m in scene.timeline_markers if m.name == 'D').frame = CORTE; INI['D'] = 4.6; ANTES_DE_SACAR = ata_cable
for f in range(CORTE - 2, fr('D', 4.5)): t = (f - CORTE) / FPS; on = t % 1.8 < 1.0; colgado.location = (-.055 + (random.uniform(-.0012, .0012) if on else 0), -.078, .005); colgado.keyframe_insert('location', frame=f)
EXPO = {'A': .5, 'D': 1.0}

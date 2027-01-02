# Final malo · plano 5 (W): la ventana del cuarto de Mikel, la misma de la intro, pero en el monte ya no hay antena. blender -b --python final1_ventana.py -- <papeles> <salida> [fotogramas] [porcentaje]
GUI = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts' + '\\'; x = open(GUI + 'intro2_antena.py', encoding='utf-8').read()
def c(p, q):
    global x
    assert x.count(p) == 1, (x.count(p), p); x = x.replace(p, q)
c("planos([('N', 0, 7)]); NF = 7 * FPS", "planos([('N', 0, 9)]); NF = 9 * FPS")
i = x.index('lat = []; f = 1'); j = x.index("[velo('nieb%d'"); x = x[:i] + x[j:]      # fuera la torre, la luz roja y su halo
i = x.index("camara('N'"); x = x[:i] + "camara('N', [(0, (-.26, -.98, 1.50)), (9, (-.15, -.62, 1.535))], [(0, (.02, .1, 1.60)), (9, (-.005, .1, 1.64))], 34, [(0, (0, .105, 1.55)), (1.8, (0, .105, 1.55)), (3.4, (1, 14, 2)), (9, (1, 14, 2))], f=2.4, vaiven=.0018); graba(1.75)"
exec(compile(x, 'ventana', 'exec'))

import bpy, sys, os
src, out = sys.argv[sys.argv.index('--') + 1:]
sc = bpy.context.scene
sc.sequence_editor_create()
st = sc.sequence_editor.strips.new_movie('m', src, 1, 1) if hasattr(sc.sequence_editor, 'strips') else sc.sequence_editor.sequences.new_movie('m', src, 1, 1)
sc.render.resolution_x, sc.render.resolution_y = 720, 960
sc.render.image_settings.file_format = 'PNG'
print('frames', st.frame_final_duration)
for f in (20, 32, 40, 72, 80, 118, 140):
    sc.frame_set(f)
    sc.render.filepath = os.path.join(out, f'f{f:03d}.png')
    bpy.ops.render.render(write_still=True)

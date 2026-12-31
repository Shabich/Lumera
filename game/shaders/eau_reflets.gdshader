shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

// L'eau qui laisse voir le fond, mousse sur les rives et renvoie le paysage.
#define REFLETS
#include "res://shaders/eau.gdshaderinc"

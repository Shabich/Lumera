shader_type spatial;
// Éclairé seulement pour recevoir les ombres du soleil : les couleurs restent celles de blocs.gdshaderinc.
render_mode cull_back, ambient_light_disabled, specular_disabled, fog_disabled;

#define OMBRES
#include "res://shaders/blocs.gdshaderinc"

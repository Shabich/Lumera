shader_type spatial;
// Les créatures : leurs couleurs, assombries par la nuit, sauf près d'un talisman qui brille.
render_mode unshaded, cull_disabled;

uniform vec3 lumiere : source_color = vec3(1.0);
#include "res://shaders/talisman.gdshaderinc"

varying vec3 monde;

void vertex() {
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	// Les couleurs des sommets sont données en sRGB.
	COLOR.rgb = mix(pow((COLOR.rgb + vec3(0.055)) / 1.055, vec3(2.4)), COLOR.rgb / 12.92, lessThan(COLOR.rgb, vec3(0.04045)));
}

void fragment() {
	ALBEDO = COLOR.rgb * max(lumiere, vec3(1.0, 0.82, 0.55) * lueur_talisman(monde) * 1.15);
}

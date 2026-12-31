shader_type spatial;
// Les géants : comme les créatures, mais ils restent visibles bien au-delà du brouillard,
// qui ne fait que les bleuir de loin.
render_mode unshaded, cull_disabled, fog_disabled;

uniform vec3 lumiere : source_color = vec3(1.0);
uniform vec3 brume : source_color = vec3(0.6, 0.7, 0.85);
uniform float debut = 120.0;
uniform float fin = 480.0;
uniform bool luit = false;
#include "res://shaders/talisman.gdshaderinc"

varying vec3 monde;

void vertex() {
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	// Les couleurs des sommets sont données en sRGB.
	COLOR.rgb = mix(pow((COLOR.rgb + vec3(0.055)) / 1.055, vec3(2.4)), COLOR.rgb / 12.92, lessThan(COLOR.rgb, vec3(0.04045)));
}

void fragment() {
	vec3 couleur = luit ? COLOR.rgb : COLOR.rgb * max(lumiere, vec3(1.0, 0.82, 0.55) * lueur_talisman(monde) * 1.15);
	float loin = smoothstep(debut, fin, distance(monde, CAMERA_POSITION_WORLD));
	ALBEDO = mix(couleur, brume, loin * (luit ? 0.6 : 0.85));
}

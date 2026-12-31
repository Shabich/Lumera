shader_type spatial;
// Les motifs du lien : la couleur vient des sommets ; un seul réglage les avive la nuit et pendant l'éclair.
render_mode unshaded, cull_disabled, depth_draw_never;

uniform float eclat = 0.5;
uniform float eclair = 0.0;

void vertex() {
	// Les couleurs des sommets sont données en sRGB.
	COLOR.rgb = mix(pow((COLOR.rgb + vec3(0.055)) / 1.055, vec3(2.4)), COLOR.rgb / 12.92, lessThan(COLOR.rgb, vec3(0.04045)));
}

void fragment() {
	ALBEDO = mix(COLOR.rgb, vec3(1.0), eclair * 0.6);
	ALPHA = eclat;
}

shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

uniform sampler2DArray albedo : source_color, filter_nearest_mipmap, repeat_enable;
uniform vec3 lumiere : source_color;
uniform vec3 brume : source_color;
uniform float brume_debut;
uniform float brume_fin;
uniform float mouvement = 1.0;

varying flat float couche;
varying float ombre;
varying vec3 monde;
varying flat float dessus;

void vertex() {
	float ciel = floor(UV2.x / 1000.0) / 15.0;
	couche = mod(UV2.x, 1000.0);
	ombre = (UV2.y - 2.0 * floor(UV2.y / 2.0)) * ciel;
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	dessus = step(0.5, NORMAL.y);
}

void fragment() {
	vec2 glisse = vec2(sin(TIME * 0.5 + monde.z * 0.4), TIME * 0.35) * 0.15 * mouvement;
	vec4 c = texture(albedo, vec3(UV + glisse, couche));
	if (dessus > 0.5) {
		// En surface, deux nappes d'échelles et de sens différents, déformées : plus de motif en grille.
		vec2 p = monde.xz + vec2(sin(monde.z * 0.21 + TIME * 0.4 * mouvement), sin(monde.x * 0.17 - TIME * 0.3 * mouvement)) * 1.6;
		vec4 large = texture(albedo, vec3(p * 0.23 + vec2(TIME * 0.02, 0.0) * mouvement, couche));
		vec4 fine = texture(albedo, vec3(vec2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8) * 0.41 - glisse, couche));
		c = mix(large, fine, 0.5);
	}
	float voile = smoothstep(brume_debut, brume_fin, length(VERTEX));
	// Vue de loin et de biais, l'eau renvoie la couleur du ciel.
	float miroir = pow(1.0 - clamp(abs(dot(normalize(NORMAL), normalize(VIEW))), 0.0, 1.0), 3.0);
	ALBEDO = mix(mix(c.rgb * lumiere * ombre, brume, miroir * 0.75), brume, voile);
	ALPHA = mix(mix(c.a, 0.95, miroir), 1.0, voile);
}

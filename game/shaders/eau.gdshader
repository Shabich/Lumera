shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

uniform sampler2DArray albedo : source_color, filter_nearest_mipmap, repeat_enable;
uniform vec3 lumiere : source_color;
uniform vec3 brume : source_color;
uniform float brume_debut;
uniform float brume_fin;
uniform float mouvement = 1.0;
uniform vec3 soleil = vec3(0.4, 0.85, 0.35);
uniform float nuit = 0.0;
uniform float effets = 1.0;
#include "res://shaders/talisman.gdshaderinc"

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
	vec3 eclairage = max(lumiere * ombre, vec3(1.0, 0.82, 0.55) * lueur_talisman(monde));
	ALBEDO = mix(mix(c.rgb * eclairage, brume, miroir * 0.75), brume, voile);
	ALPHA = mix(mix(c.a, 0.95, miroir), 1.0, voile);
	// La même brume dorée vers le soleil que sur la terre.
	float halo = pow(max(dot(normalize(monde - CAMERA_POSITION_WORLD), soleil), 0.0), 6.0) * (1.0 - nuit) * effets;
	ALBEDO += vec3(0.22, 0.12, 0.0) * halo * voile;
	if (dessus > 0.5 && effets > 0.5) {
		// Des vaguelettes, et le soleil (ou les lunes) qui scintille dessus.
		float t = TIME * mouvement;
		vec2 pente = vec2(
			cos(monde.x * 1.3 + t * 1.7) + cos((monde.x + monde.z) * 2.9 - t * 2.3) * 0.6 + cos(monde.x * 5.7 + monde.z * 2.1 + t * 3.1) * 0.35,
			cos(monde.z * 1.6 - t * 1.4) + cos((monde.z - monde.x) * 2.5 + t * 2.0) * 0.6 + cos(monde.z * 5.1 - monde.x * 2.7 - t * 2.8) * 0.35) * 0.075;
		vec3 n = normalize(vec3(-pente.x, 1.0, -pente.y));
		vec3 vers_oeil = normalize(CAMERA_POSITION_WORLD - monde);
		float eclat = pow(max(dot(reflect(-vers_oeil, n), soleil), 0.0), 120.0);
		vec3 teinte = mix(vec3(1.0, 0.93, 0.76), vec3(0.45, 0.62, 1.0), nuit);
		ALBEDO += teinte * eclat * ombre * (1.0 - voile) * 1.4;
		ALBEDO *= 1.0 + (pente.x + pente.y) * 0.35 * (1.0 - voile);
		ALPHA = max(ALPHA, eclat * (1.0 - voile));
	}
}

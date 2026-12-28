shader_type spatial;
render_mode unshaded, cull_back;

uniform sampler2DArray albedo : source_color, filter_nearest_mipmap, repeat_disable;
uniform sampler2DArray lueur : source_color, filter_nearest_mipmap, repeat_disable;
uniform vec3 lumiere : source_color;
uniform vec3 brume : source_color;
uniform float nuit;
uniform float brume_debut;
uniform float brume_fin;
uniform float couche_plante;

varying flat float couche;
varying float ombre;

void vertex() {
	couche = UV2.x;
	ombre = UV2.y;
	if (couche == couche_plante && UV.y < 0.5) {
		vec3 monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
		VERTEX.x += sin(TIME * 1.6 + monde.x + monde.z) * 0.06;
	}
}

void fragment() {
	vec4 c = texture(albedo, vec3(UV, couche));
	if (c.a < 0.5) discard;
	vec3 couleur = c.rgb * lumiere * ombre;
	couleur += texture(lueur, vec3(UV, couche)).rgb * nuit;
	float voile = smoothstep(brume_debut, brume_fin, length(VERTEX));
	ALBEDO = mix(couleur, brume, voile);
}

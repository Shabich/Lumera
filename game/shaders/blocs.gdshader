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
uniform float couche_flore = 1000.0;
uniform float couche_algue = 1000.0;
uniform float mouvement = 1.0;
uniform vec3 soleil = vec3(0.4, 0.85, 0.35);
uniform float effets = 1.0;

varying flat float couche;
varying float ciel;
varying float ombre;
varying float lampe;
varying vec3 position_monde;
varying flat vec3 normale_monde;

float hasard(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

float bruit(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hasard(i), hasard(i + vec2(1, 0)), f.x), mix(hasard(i + vec2(0, 1)), hasard(i + vec2(1, 1)), f.x), f.y);
}

void vertex() {
	ciel = floor(UV2.x / 1000.0) / 15.0;
	couche = mod(UV2.x, 1000.0);
	float paquet = floor(UV2.y / 2.0);
	ombre = UV2.y - 2.0 * paquet;
	lampe = paquet / 100.0;
	if ((couche == couche_plante || (couche >= couche_flore && couche < couche_flore + 8.0)) && UV.y < 0.5) {
		vec3 monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
		VERTEX.x += sin(TIME * 1.6 + monde.x + monde.z) * 0.06 * mouvement;
	}
	// Les algues ondulent sur toute leur hauteur : les étages restent attachés entre eux.
	if (couche == couche_algue) {
		vec3 monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
		VERTEX.x += sin(TIME * 1.1 + monde.y * 0.7 + floor(monde.x / 3.0) + floor(monde.z / 3.0)) * 0.16 * mouvement;
	}
	// Le vent dans les feuilles : les touffes du bord frémissent, par grandes rafales qui traversent la forêt.
	if (UV.x > 1.5) {
		vec3 monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
		float rafale = 0.55 + 0.45 * sin(TIME * 0.6 + (monde.x + monde.z) * 0.09);
		float pousse = rafale * 0.07 * mouvement;
		VERTEX.x += sin(TIME * 2.1 + monde.z * 1.7 + monde.y * 1.3) * pousse;
		VERTEX.z += sin(TIME * 1.7 + monde.x * 1.9 + monde.y * 1.1) * pousse * 0.8;
		VERTEX.y += sin(TIME * 2.6 + monde.x + monde.z) * pousse * 0.35;
	}
	position_monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	normale_monde = normalize(mat3(MODEL_MATRIX) * NORMAL);
}

void fragment() {
	vec2 uv = UV;
	// Les touffes au bord des feuillages : la texture découpée en petites feuilles, de plus en plus rares vers le bord.
	if (uv.x > 1.5) {
		uv.x -= 2.0;
		vec2 grille = uv * 9.0;
		grille.x += mod(floor(grille.y), 2.0) * 0.5;
		vec2 dans = abs(fract(grille) - 0.5);
		float bord = length(uv - 0.5) * 2.0;
		if (dans.x + dans.y > 0.72 || hasard(floor(grille) + couche) < bord * bord * 0.85 + 0.12) discard;
	}
	vec4 c = texture(albedo, vec3(uv, couche));
	if (c.a < 0.5) discard;
	// La lampe ne s'ajoute pas au jour : elle le remplace là où il fait plus sombre.
	vec3 eclairage = max(lumiere * ciel, vec3(1.0, 0.82, 0.55) * lampe * 1.15);
	vec3 couleur = c.rgb * eclairage * ombre;
	// Le soleil : chaud sur les faces qu'il touche, bleuté à l'ombre. Seulement à ciel ouvert et de jour.
	float dehors = ciel * ciel * (1.0 - nuit) * effets;
	float touche = max(dot(normale_monde, soleil), 0.0);
	couleur *= mix(vec3(1.0), mix(vec3(0.86, 0.91, 1.05), vec3(1.17, 1.07, 0.91), touche), dehors);
	// L'ombre des nuages glisse sur le paysage.
	vec2 p = position_monde.xz / 55.0 + vec2(TIME * 0.035, TIME * 0.014) * mouvement;
	float passage = smoothstep(0.52, 0.72, bruit(p) * 0.65 + bruit(p * 2.3) * 0.35);
	couleur *= 1.0 - 0.22 * passage * dehors * max(normale_monde.y, 0.25);
	// Ce qui luit se voit la nuit, et toujours dans les grottes.
	couleur += texture(lueur, vec3(uv, couche)).rgb * max(nuit, 1.0 - ciel);
	float voile = smoothstep(brume_debut, brume_fin, length(VERTEX));
	// Sous terre, le lointain se perd dans le noir et non dans la couleur du ciel.
	// Vers le soleil, la brume se dore ; au petit matin et le soir, elle traîne au ras de l'eau (niveau 192).
	float jour = (1.0 - nuit) * effets;
	float halo = pow(max(dot(normalize(position_monde - CAMERA_POSITION_WORLD), soleil), 0.0), 6.0) * jour;
	vec3 air = brume + vec3(0.22, 0.12, 0.0) * halo;
	float rasant = (1.0 - smoothstep(0.15, 0.55, soleil.y)) * jour;
	float nappe = rasant * smoothstep(207.0, 193.0, position_monde.y) * smoothstep(12.0, 70.0, length(VERTEX))
		* (0.3 + 0.7 * bruit(position_monde.xz / 22.0 + vec2(TIME * 0.02 * mouvement, 0.0)));
	couleur = mix(couleur, mix(air, vec3(0.95, 0.93, 0.92), 0.4) * ciel, nappe * 0.7);
	ALBEDO = mix(couleur, air * ciel, voile);
}

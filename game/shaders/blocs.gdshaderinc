// Le dessin des blocs, commun aux deux versions : sans ombres (blocs.gdshader) et avec (blocs_ombres.gdshader).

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
uniform float sous_eau = 0.0;   // 1 quand la tête est sous la surface
#include "res://shaders/talisman.gdshaderinc"
#ifdef OMBRES
uniform float force_ombre = 1.0;   // faiblit quand le soleil est bas ou sous la pluie
uniform int plantes[32];           // un bit par texture : les plantes ne portent pas d'ombre
#endif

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
#ifdef OMBRES
	// Herbes, fleurs et touffes de feuilles qui bougent : pas d'ombre (moins de calculs, aucun scintillement).
	int tuile = int(couche);
	if (IN_SHADOW_PASS && (UV.x > 1.5 || ((plantes[tuile >> 5] >> (tuile & 31)) & 1) != 0)) VERTEX = vec3(0.0);
#endif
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
	// Le talisman compte comme une lampe qu'on porte sur soi.
	float chaud = max(lampe, lueur_talisman(position_monde));
	vec3 eclairage = max(lumiere * ciel, vec3(1.0, 0.82, 0.55) * chaud * 1.15);
	vec3 couleur = c.rgb * eclairage * ombre;
	// Le soleil : chaud sur les faces qu'il touche, bleuté à l'ombre. Seulement à ciel ouvert et de jour.
	float dehors = ciel * ciel * (1.0 - nuit) * effets;
	float touche = max(dot(normale_monde, soleil), 0.0);
	vec3 teinte = mix(vec3(0.89, 0.93, 1.07), vec3(1.36, 1.19, 0.87), touche);
	couleur *= mix(vec3(1.0), teinte, dehors);
#ifdef OMBRES
	// Ce que l'ombre enlève : seulement aux faces que le soleil (ou la lune) touche. La lumière des lampes reste.
	float part = smoothstep(0.0, 0.2, touche) * force_ombre;
	vec3 eclairage_ombre = max(lumiere * ciel * (1.0 - 0.35 * nuit * part), vec3(1.0, 0.82, 0.55) * chaud * 1.15);
	vec3 perdu = max(couleur - c.rgb * eclairage_ombre * ombre * mix(vec3(1.0), mix(teinte, vec3(0.54, 0.60, 0.76), part), dehors), vec3(0.0));
#endif
	// L'ombre des nuages glisse sur le paysage.
	float passage = 0.0;
	// La nuit et sous terre, aucune ombre de nuage à calculer.
	if (dehors > 0.01) {
		vec2 p = position_monde.xz / 55.0 + vec2(TIME * 0.035, TIME * 0.014) * mouvement;
		passage = smoothstep(0.52, 0.72, bruit(p) * 0.65 + bruit(p * 2.3) * 0.35);
	}
	float nuage = 1.0 - 0.22 * passage * dehors * max(normale_monde.y, 0.25);
	couleur *= nuage;
	// Sous l'eau, les vagues dessinent des filets de lumière qui glissent sur les fonds.
	if (sous_eau > 0.5) {
		vec2 q = position_monde.xz + position_monde.y * 0.35;
		float t = TIME * mouvement;
		float a = sin(q.x * 2.1 + t * 1.3 + sin(q.y * 2.7 - t * 0.9) * 1.4);
		float b = sin(q.y * 2.3 - t * 1.1 + sin(q.x * 3.1 + t * 0.7) * 1.4);
		float c2 = sin((q.x + q.y) * 1.6 + t * 0.8 + sin((q.x - q.y) * 2.2) * 1.2);
		float filet = pow(1.0 - min(abs(a + b + c2) * 0.55, 1.0), 4.0);
		// Plus faibles en profondeur (la surface est au niveau 192), nuls la nuit et sur les dessous.
		float fort = exp(-max(192.0 - position_monde.y, 0.0) * 0.025) * (1.0 - nuit) * effets * max(normale_monde.y, 0.2);
		couleur += c.rgb * vec3(0.55, 0.9, 1.0) * filet * fort * 0.8;
	}
	// Ce qui luit se voit la nuit, et toujours dans les grottes.
	couleur += texture(lueur, vec3(uv, couche)).rgb * max(nuit, 1.0 - ciel);
	float voile = smoothstep(brume_debut, brume_fin, length(VERTEX));
	// Sous terre, le lointain se perd dans le noir et non dans la couleur du ciel.
	// Vers le soleil, la brume se dore ; au petit matin et le soir, elle traîne au ras de l'eau (niveau 192).
	float jour = (1.0 - nuit) * effets;
	float halo = pow(max(dot(normalize(position_monde - CAMERA_POSITION_WORLD), soleil), 0.0), 4.0) * jour;
	vec3 air = brume + vec3(0.36, 0.22, 0.01) * halo;
	// L'air chargé de soleil : un voile doré sur ce qui est devant l'astre, même près.
	couleur += vec3(0.16, 0.10, 0.02) * halo * ciel * smoothstep(8.0, 90.0, length(VERTEX));
	float rasant = (1.0 - smoothstep(0.15, 0.55, soleil.y)) * jour;
	float nappe = rasant * smoothstep(207.0, 193.0, position_monde.y) * smoothstep(12.0, 70.0, length(VERTEX));
	// Le bruit de la nappe n'est calculé que là où il y en a une : au lever et au coucher, au ras de l'eau.
	if (nappe > 0.005) nappe *= 0.3 + 0.7 * bruit(position_monde.xz / 22.0 + vec2(TIME * 0.02 * mouvement, 0.0));
	couleur = mix(couleur, mix(air, vec3(0.95, 0.93, 0.92), 0.4) * ciel, nappe * 0.7);
	vec3 fini = mix(couleur, air * ciel, voile);
#ifdef OMBRES
	// La brume efface les ombres comme le reste. Le moteur ajoute ALBEDO là où le soleil arrive (voir light).
	perdu *= nuage * (1.0 - nappe * 0.7) * (1.0 - voile);
	ALBEDO = perdu;
	EMISSION = max(fini - perdu, vec3(0.0));
#else
	ALBEDO = fini;
#endif
}

#ifdef OMBRES
void light() {
	// ATTENUATION vaut 0 à l'ombre et 1 au soleil.
	if (LIGHT_IS_DIRECTIONAL) DIFFUSE_LIGHT += vec3(ATTENUATION);
}
#endif

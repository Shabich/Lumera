// Le dessin de l'eau, commun aux deux versions : simple (eau.gdshader, qualité basse)
// et avec profondeur, écume et reflets du paysage (eau_reflets.gdshader).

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
#ifdef REFLETS
uniform sampler2D ecran : hint_screen_texture, filter_linear, repeat_disable;
uniform sampler2D profondeur : hint_depth_texture, filter_nearest, repeat_disable;
#endif

varying flat float couche;
varying float ombre;
varying float ciel_vu;
varying vec3 monde;
varying flat float dessus;

void vertex() {
	float ciel = floor(UV2.x / 1000.0) / 15.0;
	couche = mod(UV2.x, 1000.0);
	ombre = (UV2.y - 2.0 * floor(UV2.y / 2.0)) * ciel;
	ciel_vu = ciel;
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	dessus = step(0.5, NORMAL.y);
}

#ifdef REFLETS
// La distance devant la caméra d'après la profondeur, sans multiplier de matrice à chaque lecture.
float loin(vec2 uv, mat4 projection) {
	return projection[3][2] / (textureLod(profondeur, uv, 0.0).r + projection[2][2]);
}

// Le point du décor derrière un point de l'écran, vu depuis la caméra.
vec3 derriere(vec2 uv, mat4 projection) {
	float z = loin(uv, projection);
	return vec3((uv * 2.0 - 1.0 - vec2(projection[2][0], projection[2][1])) * z / vec2(projection[0][0], projection[1][1]), -z);
}

vec2 sur_ecran(vec3 p, mat4 projection) {
	return (vec2(projection[0][0] * p.x, projection[1][1] * p.y) / -p.z - vec2(projection[2][0], projection[2][1])) * 0.5 + 0.5;
}

// On avance le long du rayon renvoyé jusqu'à passer derrière le décor, à pas de plus en plus grands.
vec4 reflet(vec3 depart, vec3 rayon, mat4 projection, float hasard) {
	float pas = 0.7;
	vec3 avant = depart;
	vec3 p = depart + rayon * pas * hasard;
	for (int i = 0; i < 11; i++) {
		p += rayon * pas;
		if (p.z > -0.1) break;
		vec2 uv = sur_ecran(p, projection);
		if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) break;
		float ecart = -loin(uv, projection) - p.z;
		if (ecart > 0.0 && ecart < pas * 1.6 + 0.6) {
			vec3 a = avant, b = p;
			for (int j = 0; j < 3; j++) {
				vec3 m = (a + b) * 0.5;
				if (-loin(sur_ecran(m, projection), projection) > m.z) b = m; else a = m;
			}
			uv = sur_ecran(b, projection);
			vec2 bord = smoothstep(vec2(0.0), vec2(0.08), uv) * smoothstep(vec2(0.0), vec2(0.08), 1.0 - uv);
			return vec4(textureLod(ecran, uv, 0.0).rgb, bord.x * bord.y);
		}
		avant = p;
		pas *= 1.55;
	}
	return vec4(0.0);
}

// Les filets de lumière que les vagues dessinent sur le fond.
float caustiques(vec2 q, float t) {
	float a = sin(q.x * 2.1 + t * 1.3 + sin(q.y * 2.7 - t * 0.9) * 1.4);
	float b = sin(q.y * 2.3 - t * 1.1 + sin(q.x * 3.1 + t * 0.7) * 1.4);
	float c = sin((q.x + q.y) * 1.6 + t * 0.8 + sin((q.x - q.y) * 2.2) * 1.2);
	return pow(1.0 - min(abs(a + b + c) * 0.55, 1.0), 4.0);
}
#endif

void fragment() {
	vec2 glisse = vec2(sin(TIME * 0.5 + monde.z * 0.4), TIME * 0.35) * 0.15 * mouvement;
	vec4 c = texture(albedo, vec3(UV + glisse, couche));
	if (dessus > 0.5) {
		// En surface, deux nappes d'échelles et de sens différents, déformées : plus de motif en grille.
		vec2 p = monde.xz + vec2(sin(monde.z * 0.21 + TIME * 0.4 * mouvement), sin(monde.x * 0.17 - TIME * 0.3 * mouvement)) * 1.6;
		vec4 large = texture(albedo, vec3(p * 0.23 + vec2(TIME * 0.02, 0.0) * mouvement, couche));
		vec4 fine = texture(albedo, vec3(vec2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8) * 0.41 - glisse, couche));
		c = mix(large, fine, 0.5);
#ifdef REFLETS
		// La trame du dessin s'efface en partie : les reflets et les vagues font le relief.
		c.rgb = mix(c.rgb, textureLod(albedo, vec3(0.5, 0.5, couche), 6.0).rgb, 0.65);
#endif
	}
	float distance_oeil = length(VERTEX);
	float voile = smoothstep(brume_debut, brume_fin, distance_oeil);
	// Vue de loin et de biais, l'eau renvoie la couleur du ciel.
	float miroir = pow(1.0 - clamp(abs(dot(normalize(NORMAL), normalize(VIEW))), 0.0, 1.0), 3.0);
	vec3 eclairage = max(lumiere * ombre, vec3(1.0, 0.82, 0.55) * lueur_talisman(monde));
	vec3 couleur = mix(mix(c.rgb * eclairage, brume, miroir * 0.75), brume, voile);
	float opacite = mix(mix(c.a, 0.95, miroir), 1.0, voile);
	float eclat = 0.0;
	float houle = 0.0;
	vec3 vers_oeil = normalize(CAMERA_POSITION_WORLD - monde);
	vec2 pente = vec2(0.0);
	if (dessus > 0.5 && effets > 0.5) {
		// Des vaguelettes, et le soleil (ou les lunes) qui scintille dessus.
		float t = TIME * mouvement;
		// Le plan est d'abord tordu : les vagues ne dessinent jamais de quadrillage.
		vec2 q = monde.xz + 1.7 * sin(monde.zx * vec2(0.23, 0.31) + t * 0.27) + 0.8 * sin(monde.zx * vec2(0.71, 0.57) - t * 0.4);
		pente = vec2(0.0);
		vec2 sens = vec2(0.8, 0.6);
		float longueur = 1.15, force_vague = 1.0;
		for (int i = 0; i < 5; i++) {
			pente += sens * cos(dot(q, sens) * longueur + t * (1.3 + longueur * 0.45)) * force_vague;
			sens = mat2(vec2(-0.737, 0.676), vec2(-0.676, -0.737)) * sens;
			longueur *= 1.43;
			force_vague *= 0.74;
		}
		pente *= 0.085;
		// Au loin, les vaguelettes deviendraient du grain : elles s'aplatissent.
		pente *= 1.0 / (1.0 + distance_oeil * 0.04);
		vec3 n = normalize(vec3(-pente.x, 1.0, -pente.y));
		eclat = pow(max(dot(reflect(-vers_oeil, n), soleil), 0.0), 140.0) * ombre * (1.0 - voile);
		houle = (pente.x + pente.y) * 0.35 * (1.0 - voile);
	}
#ifdef REFLETS
	if (dessus > 0.5 && vers_oeil.y > 0.0) {
		vec3 n = normalize(vec3(-pente.x, 1.0, -pente.y));
		// Ce qu'on voit à travers : le fond, un peu déformé par les vagues.
		vec3 fond = derriere(SCREEN_UV, PROJECTION_MATRIX);
		float epaisseur = max(length(fond) - distance_oeil, 0.0);
		float creux = max(monde.y - (INV_VIEW_MATRIX * vec4(fond, 1.0)).y, 0.0);
		float transparence = exp(-epaisseur * 0.13 - creux * 0.12);
		vec3 masse = c.rgb * eclairage * 0.8;
		// En eau profonde on ne voit plus le fond : rien à aller lire.
		if (transparence > 0.04) {
			vec2 uv = SCREEN_UV + pente * 0.10 * clamp(epaisseur, 0.0, 1.0) / max(distance_oeil * 0.2, 1.0);
			vec3 devie = derriere(uv, PROJECTION_MATRIX);
			// Ce qui est devant l'eau ne doit pas être emporté par la déformation.
			if (length(devie) < distance_oeil) { uv = SCREEN_UV; devie = fond; }
			epaisseur = max(length(devie) - distance_oeil, 0.0);
			vec3 point = (INV_VIEW_MATRIX * vec4(devie, 1.0)).xyz;
			creux = max(monde.y - point.y, 0.0);
			transparence = exp(-epaisseur * 0.13 - creux * 0.12);
			vec3 dessous = textureLod(ecran, uv, 0.0).rgb;
			float lumiere_fond = smoothstep(0.1, 0.8, creux) * exp(-creux * 0.22) * (1.0 - nuit) * ciel_vu;
			if (lumiere_fond > 0.03 && distance_oeil < 60.0)
				dessous *= 1.0 + caustiques(point.xz + pente * 2.0, TIME * mouvement) * 0.9 * lumiere_fond;
			// Peu profond : clair et turquoise ; profond : la couleur de l'eau reprend le dessus.
			vec3 eau_claire = mix(vec3(1.0), vec3(0.55, 0.95, 0.92), clamp(creux * 0.5, 0.0, 1.0));
			masse = mix(masse, dessous * eau_claire, transparence);
		}
		// Ce que la surface renvoie : le ciel, puis le paysage quand le rayon le rencontre.
		float jour = 1.0 - nuit;
		vec3 monde_rayon = reflect(-vers_oeil, n);
		monde_rayon.y = abs(monde_rayon.y);
		float haut = smoothstep(0.0, 0.75, monde_rayon.y);
		vec3 renvoi = mix(brume, brume * mix(vec3(0.55, 0.72, 0.98), vec3(0.42, 0.40, 0.72), nuit), haut);
		renvoi += vec3(0.45, 0.28, 0.08) * pow(max(dot(monde_rayon, soleil), 0.0), 12.0) * jour * ciel_vu;
		renvoi *= mix(0.25, 1.0, ciel_vu);
		float part = 0.04 + 0.96 * pow(1.0 - clamp(dot(vers_oeil, n), 0.0, 1.0), 4.0);
		// Le paysage n'est cherché que là où son reflet se voit : vue rasante, pas trop loin, rayon pas trop raide.
		if (part > 0.09 && distance_oeil < min(brume_fin * 0.8, 110.0) && monde_rayon.y < 0.55) {
			vec3 rayon = normalize((VIEW_MATRIX * vec4(monde_rayon, 0.0)).xyz);
			float decale = fract(52.98 * fract(dot(FRAGCOORD.xy, vec2(0.0671, 0.0058))));
			vec4 paysage = reflet(VERTEX, rayon, PROJECTION_MATRIX, decale);
			renvoi = mix(renvoi, paysage.rgb, paysage.a);
		}
		couleur = mix(masse, renvoi, part);
		// L'écume : un liseré qui vient et repart sur la rive, troué par endroits.
		float rive = 1.0 - smoothstep(0.0, 0.34, min(creux, epaisseur));
		float vague = 0.5 + 0.5 * sin(creux * 18.0 - TIME * 2.2 * mouvement + sin(monde.x * 2.3) + sin(monde.z * 2.9));
		float trous = 0.5 + 0.5 * sin(monde.x * 7.3 + sin(monde.z * 5.1 + TIME * 0.8 * mouvement) * 2.0) * sin(monde.z * 6.7 + sin(monde.x * 4.3) * 2.0);
		float ecume = rive * smoothstep(0.55, 0.95, vague * 0.45 + trous * 0.3 + rive * 0.45);
		couleur = mix(couleur, vec3(0.93, 0.97, 1.0) * eclairage, ecume * 0.6);
		couleur = mix(couleur, brume, voile);
		// Tout est déjà mélangé ici : la surface se dessine pleine.
		opacite = 1.0;
	}
#endif
	ALBEDO = couleur;
	ALPHA = opacite;
	// La même brume dorée vers le soleil que sur la terre.
	float halo = pow(max(dot(-vers_oeil, soleil), 0.0), 4.0) * (1.0 - nuit) * effets;
	ALBEDO += vec3(0.36, 0.22, 0.01) * halo * voile;
	if (dessus > 0.5 && effets > 0.5) {
		vec3 teinte = mix(vec3(1.0, 0.78, 0.38), vec3(0.45, 0.62, 1.0), nuit);
		ALBEDO += teinte * eclat * 2.2;
		ALBEDO *= 1.0 + houle;
		ALPHA = max(ALPHA, min(eclat, 1.0));
	}
}

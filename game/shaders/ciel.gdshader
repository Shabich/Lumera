// Le ciel : dégradé, nuages qui dérivent, étoiles, la grande lune en croissant et sa compagne.
shader_type sky;

uniform vec3 couleur : source_color;   // la même que le lointain, pour que l'horizon se fonde
uniform float nuit = 0.0;
uniform float soir = 0.0;               // 1 au lever et au coucher
uniform float couchant = -1.0;          // de quel côté est le soleil (est : 1, ouest : -1)
uniform float pluie = 0.0;
uniform float uni = 0.0;               // sous l'eau ou sous terre : plus rien qu'une couleur
uniform vec3 soleil = vec3(0.4, 0.85, 0.35);

float hasard(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

float bruit(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hasard(i), hasard(i + vec2(1, 0)), f.x), mix(hasard(i + vec2(0, 1)), hasard(i + vec2(1, 1)), f.x), f.y);
}

float nuage(vec2 p) {
	float v = 0.0, a = 0.5;
	for (int i = 0; i < 4; i++) { v += a * bruit(p); p *= 2.13; a *= 0.5; }
	// La cinquième couche, invisible, remplacée par sa moyenne.
	v += a * 0.5;
	return v;
}

// Un astre rond : renvoie sa couleur et son opacité, éclairé d'un côté.
vec4 astre(vec3 dir, vec3 centre, float rayon, vec3 teinte, vec3 bande, float rayures) {
	vec3 droite = normalize(cross(centre, vec3(0, 1, 0)));
	vec3 haut = cross(droite, centre);
	if (dot(dir, centre) <= 0.0) return vec4(0.0);
	vec2 p = vec2(dot(dir, droite), dot(dir, haut)) / rayon;
	float d = length(p);
	if (d > 1.0) return vec4(0.0);
	float relief = sqrt(1.0 - d * d);
	float jour = clamp(dot(vec3(p, relief), normalize(vec3(-0.7, 0.35, 0.45))) * 1.3 + 0.18, 0.06, 1.0);
	float tourbillon = nuage(p * vec2(2.0, 6.0) + 3.0);
	float raie = sin((p.y + tourbillon * 0.35) * rayures) * 0.5 + 0.5;
	vec3 c = mix(teinte, bande, raie);
	return vec4(c * jour, smoothstep(1.0, 0.97, d));
}

void sky() {
	// La petite image du ciel que le moteur garde pour les reflets ne sert à rien ici : pas de calcul.
	if (AT_CUBEMAP_PASS) {
		COLOR = couleur;
	} else {
	vec3 dir = EYEDIR;
	float h = max(dir.y, 0.0);
	vec3 zenith = couleur * mix(vec3(0.55, 0.72, 0.98), vec3(0.42, 0.40, 0.72), nuit);
	vec3 c = mix(couleur, zenith, smoothstep(0.0, 0.75, h));
	// Le soir : or à l'horizon du soleil, rose au-dessus, puis un bleu profond.
	float vers = max(0.0, dot(normalize(vec3(dir.x, 0.0, dir.z)), vec3(couchant, 0.0, 0.0)));
	vec3 crepuscule = mix(couleur, vec3(0.86, 0.36, 0.50), smoothstep(0.02, 0.24, h));
	crepuscule = mix(crepuscule, vec3(0.13, 0.17, 0.46), smoothstep(0.18, 0.62, h));
	crepuscule += vec3(0.55, 0.30, 0.02) * pow(vers, 3.0) * (1.0 - smoothstep(0.0, 0.3, h));
	c = mix(c, crepuscule, soir);

	// Une voie lumineuse et des étoiles.
	if (dir.y > -0.05) {
		float voie = 1.0 - smoothstep(0.0, 0.45, abs(dot(dir, normalize(vec3(0.5, 0.35, 0.8)))));
		c += vec3(0.10, 0.07, 0.22) * voie * nuage(dir.xz * 7.0 + dir.y * 5.0) * nuit;
		vec2 grille = vec2(atan(dir.x, dir.z) * 120.0, dir.y * 140.0);
		vec2 case_etoile = floor(grille);
		float g = hasard(case_etoile);
		// Un point rond, placé au hasard dans sa case.
		vec2 ecart_etoile = fract(grille) - 0.25 - 0.5 * vec2(hasard(case_etoile + 3.0), hasard(case_etoile + 5.0));
		float point = 1.0 - smoothstep(0.08, 0.14 + 0.1 * hasard(case_etoile + 11.0), length(ecart_etoile));
		float eclat = step(0.975 - voie * 0.03, g) * point * (0.65 + 0.35 * sin(TIME * 2.0 + g * 80.0));
		c += mix(vec3(0.7, 0.85, 1.0), vec3(1.0, 0.8, 0.95), hasard(case_etoile + 7.0)) * eclat * nuit * smoothstep(0.02, 0.2, h);
	}

	// Le soleil : un disque doré, sa couronne et une large chaleur autour ; plus orangé et plus large le soir.
	float vers_soleil = max(dot(dir, soleil), 0.0);
	float clarte = (1.0 - nuit) * (1.0 - pluie);
	vec3 or_soleil = mix(vec3(1.0, 0.70, 0.22), vec3(1.0, 0.50, 0.20), soir);
	// Une grande chaleur dorée, puis de plus en plus vive en approchant du disque.
	c = mix(c, c * vec3(1.14, 1.02, 0.80), pow(vers_soleil, 3.0) * clarte);
	c += or_soleil * (pow(vers_soleil, 4.0) * 0.08 + pow(vers_soleil, 14.0) * (0.18 + 0.16 * soir) + pow(vers_soleil, 180.0) * 0.70) * clarte;
	float disque_soleil = smoothstep(0.99885, 0.99925, vers_soleil);
	c = mix(c, vec3(1.0, 0.86, 0.46) * 1.45 + or_soleil * 0.35, disque_soleil * clarte * smoothstep(-0.02, 0.03, dir.y));

	// La grande lune en croissant, et sa petite compagne. Discrètes le jour, claires la nuit.
	float presence = mix(0.4, 1.0, nuit) * (1.0 - pluie);
	vec3 lune = normalize(vec3(-0.45, 0.46, -0.76));
	float lueur = pow(max(dot(dir, lune), 0.0), 220.0);
	c += vec3(0.30, 0.34, 0.52) * lueur * (0.25 + 0.75 * nuit) * (1.0 - pluie);
	if (dot(dir, lune) > 0.0) {
		vec3 droite = normalize(cross(lune, vec3(0, 1, 0)));
		vec3 haut = cross(droite, lune);
		vec2 p = vec2(dot(dir, droite), dot(dir, haut)) / 0.085;
		float d = length(p);
		float disque = smoothstep(1.0, 0.95, d);
		// Le croissant : le disque moins un second disque décalé.
		float croissant = disque * smoothstep(0.90, 0.98, length(p - vec2(0.44, 0.24)));
		float crateres = nuage(p * 3.5 + 11.0);
		vec3 argent = mix(vec3(0.99, 0.95, 0.84), vec3(0.78, 0.80, 0.90), smoothstep(0.35, 0.65, crateres));
		c = mix(c, argent * (1.0 + 0.12 * (1.0 - d)), croissant * presence);
		// Le reste du disque se devine à peine, la nuit.
		c = mix(c, vec3(0.34, 0.38, 0.58), (disque - croissant) * 0.22 * nuit * (1.0 - pluie));
	}
	vec4 l2 = astre(dir, normalize(vec3(-0.72, 0.62, -0.3)), 0.016, vec3(0.98, 0.82, 0.70), vec3(0.88, 0.66, 0.66), 4.0);
	c = mix(c, l2.rgb, l2.a * presence);

	// Les nuages, en perspective vers l'horizon.
	if (dir.y > 0.0) {
		vec2 p = dir.xz / (dir.y + 0.12) * 1.5 + vec2(TIME * 0.008, TIME * 0.003);
		float torsion = nuage(p * 1.7);
		float masse = nuage(p + torsion);
		float couverture = mix(0.54, 0.25, pluie);
		float densite = smoothstep(couverture, couverture + 0.24, masse) * smoothstep(0.0, 0.16, dir.y);
		float dessus = nuage(p + vec2(0.0, 0.22) + torsion);
		vec3 blanc = mix(mix(vec3(0.72, 0.80, 0.93), vec3(1.0, 0.98, 0.97), smoothstep(-0.05, 0.08, masse - dessus)),
			couleur * 1.55 + vec3(0.02, 0.03, 0.07), nuit);
		blanc = mix(blanc, couleur * 0.9, pluie * 0.7);
		c = mix(c, blanc, densite * mix(0.9, 0.55, nuit));
	}
	// Les rayons, par-dessus les nuages : ils tournent très lentement autour du disque.
	if (vers_soleil > 0.6 && clarte > 0.01) {
		vec3 cote = normalize(cross(soleil, vec3(0, 1, 0)));
		float a = atan(dot(dir, cross(cote, soleil)), dot(dir, cote));
		// Des multiples entiers : aucune couture quand on fait le tour.
		float rayons = sin(a * 9.0 + TIME * 0.12) * sin(a * 5.0 - TIME * 0.07) * 0.5 + 0.5 * sin(a * 17.0 + TIME * 0.05) * 0.5 + 0.3;
		c += or_soleil * pow(max(rayons, 0.0), 2.0) * pow(vers_soleil, 16.0) * 0.30 * clarte;
	}
	COLOR = mix(c, couleur, uni);
	}
}

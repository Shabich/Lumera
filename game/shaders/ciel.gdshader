// Le ciel : dégradé, nuages qui dérivent, étoiles, la géante à anneaux et ses deux lunes.
shader_type sky;

uniform vec3 couleur : source_color;   // la même que le lointain, pour que l'horizon se fonde
uniform float nuit = 0.0;
uniform float pluie = 0.0;
uniform float uni = 0.0;               // sous l'eau ou sous terre : plus rien qu'une couleur

float hasard(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

float bruit(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hasard(i), hasard(i + vec2(1, 0)), f.x), mix(hasard(i + vec2(0, 1)), hasard(i + vec2(1, 1)), f.x), f.y);
}

float nuage(vec2 p) {
	float v = 0.0, a = 0.5;
	for (int i = 0; i < 5; i++) { v += a * bruit(p); p *= 2.13; a *= 0.5; }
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
	// Un grand cyclone, comme un œil.
	float oeil = length((p - vec2(0.25, -0.22)) * vec2(1.0, 2.0));
	c = mix(c, vec3(0.92, 0.62, 0.85), (1.0 - smoothstep(0.1, 0.24, oeil)) * step(8.0, rayures));
	return vec4(c * jour, smoothstep(1.0, 0.97, d));
}

void sky() {
	vec3 dir = EYEDIR;
	float h = max(dir.y, 0.0);
	vec3 zenith = couleur * mix(vec3(0.55, 0.72, 0.98), vec3(0.42, 0.40, 0.72), nuit);
	vec3 c = mix(couleur, zenith, smoothstep(0.0, 0.75, h));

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

	// La géante et son anneau, puis les lunes. Pâles le jour, éclatantes la nuit.
	float presence = mix(0.32, 1.0, nuit) * (1.0 - pluie);
	vec3 geante = normalize(vec3(-0.45, 0.42, -0.78));
	vec4 a = astre(dir, geante, 0.23, vec3(0.30, 0.46, 0.86), vec3(0.74, 0.82, 0.98), 17.0);
	float lueur = pow(max(dot(dir, geante), 0.0), 60.0);
	c += vec3(0.18, 0.22, 0.45) * lueur * nuit * (1.0 - pluie);
	c = mix(c, a.rgb + c * 0.25 * (1.0 - nuit), a.a * presence);
	vec3 axe = normalize(vec3(0.28, 0.93, 0.22));
	float plan = dot(dir, axe) - dot(geante, axe) * dot(dir, geante);
	vec3 ecart = dir - geante * dot(dir, geante) - axe * plan;
	float anneau = length(vec2(length(ecart), plan * 4.2));
	if (anneau > 0.27 && anneau < 0.42 && dot(dir, geante) > 0.0 && (a.a < 0.5 || plan < 0.0)) {
		float sillons = 0.55 + 0.45 * sin(anneau * 260.0);
		c = mix(c, vec3(0.80, 0.72, 0.96), sillons * 0.55 * presence);
	}
	vec4 l1 = astre(dir, normalize(vec3(-0.08, 0.55, -0.83)), 0.038, vec3(0.75, 0.93, 0.95), vec3(0.55, 0.75, 0.85), 5.0);
	vec4 l2 = astre(dir, normalize(vec3(-0.72, 0.62, -0.3)), 0.024, vec3(0.98, 0.78, 0.66), vec3(0.85, 0.6, 0.6), 4.0);
	c = mix(c, l1.rgb, l1.a * presence);
	c = mix(c, l2.rgb, l2.a * presence);

	// Les nuages, en perspective vers l'horizon.
	if (dir.y > 0.0) {
		vec2 p = dir.xz / (dir.y + 0.12) * 1.5 + vec2(TIME * 0.008, TIME * 0.003);
		float masse = nuage(p + nuage(p * 1.7));
		float couverture = mix(0.54, 0.25, pluie);
		float densite = smoothstep(couverture, couverture + 0.24, masse) * smoothstep(0.0, 0.16, dir.y);
		float dessus = nuage(p * 1.0 + vec2(0.0, 0.22) + nuage(p * 1.7));
		vec3 blanc = mix(mix(vec3(0.72, 0.80, 0.93), vec3(1.0, 0.98, 0.97), smoothstep(-0.05, 0.08, masse - dessus)),
			couleur * 1.55 + vec3(0.02, 0.03, 0.07), nuit);
		blanc = mix(blanc, couleur * 0.9, pluie * 0.7);
		c = mix(c, blanc, densite * mix(0.9, 0.55, nuit));
	}
	COLOR = mix(c, couleur, uni);
}

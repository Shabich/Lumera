// La lumière du talisman : xyz = le joueur, w = jusqu'où elle porte, en blocs (0 : pas de talisman).
// Douce et fixe (aucun scintillement). Elle ne compte que là où il fait plus sombre qu'elle.
uniform vec4 halo;

float lueur_halo(vec3 p) {
	if (halo.w <= 0.0) return 0.0;
	return 0.85 * (1.0 - smoothstep(0.2, 1.0, distance(p, halo.xyz) / halo.w));
}

// Un banc de nuages en volume : on avance le long du regard dans une boîte, et on s'arrête
// au premier obstacle. C'est ce qui permet aux nuages de s'enrouler autour des îles.
shader_type spatial;
render_mode unshaded, cull_front, depth_draw_never, depth_test_disabled, blend_mix, fog_disabled;

uniform sampler2D profondeur : hint_depth_texture, filter_nearest;
uniform sampler3D grain : filter_linear, repeat_enable;
uniform vec3 haut : source_color;
uniform vec3 bas : source_color;
uniform vec3 lointain : source_color;
uniform float densite = 1.0;
uniform float mouvement = 1.0;
instance uniform float graine = 0.0;

varying vec3 monde;

void vertex() {
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

float matiere(vec3 local, vec3 p, bool detail) {
	// Un ellipsoïde au ventre plat, rongé par le bruit.
	vec3 q = local * 2.0;
	q.y *= q.y < 0.0 ? 1.5 : 1.0;
	float forme = 1.0 - length(q);
	if (forme < -0.45) return 0.0;
	vec3 glisse = vec3(TIME * 0.45, 0.0, TIME * 0.2) * mouvement + vec3(graine * 37.0);
	float gros = texture(grain, (p + glisse) / 46.0).r;
	// Pour l'ombrage, les grandes masses suffisent.
	float fin = detail ? texture(grain, (p + glisse * 1.7) / 15.0).r : 0.5;
	// Le bruit ne doit jamais toucher les parois de la boîte, sinon le nuage est coupé net.
	float bord = 1.0 - smoothstep(0.68, 0.98, length(local * 2.0));
	return clamp((forme + (gros - 0.52) * 1.9 + (fin - 0.5) * 0.9) * 2.6, 0.0, 1.0) * bord;
}

void fragment() {
	vec3 oeil = CAMERA_POSITION_WORLD;
	vec3 regard = normalize(monde - oeil);
	mat4 vers_boite = inverse(MODEL_MATRIX);
	vec3 o = (vers_boite * vec4(oeil, 1.0)).xyz;
	vec3 d = (vers_boite * vec4(regard, 0.0)).xyz;
	vec3 a = (vec3(-0.5) - o) / d, b = (vec3(0.5) - o) / d;
	vec3 pres = min(a, b), loin = max(a, b);
	float t0 = max(max(pres.x, pres.y), max(pres.z, 0.0));
	float t1 = min(min(loin.x, loin.y), loin.z);

	float z = texture(profondeur, SCREEN_UV).r;
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	vec3 ndc = vec3(SCREEN_UV, z) * 2.0 - 1.0;
#else
	vec3 ndc = vec3(SCREEN_UV * 2.0 - 1.0, z);
#endif
	vec4 vue = INV_PROJECTION_MATRIX * vec4(ndc, 1.0);
	t1 = min(t1, length(vue.xyz / vue.w));
	if (t1 <= t0) discard;

	float pas = (t1 - t0) / 16.0;
	// Un départ légèrement décalé d'un point à l'autre évite les tranches visibles.
	float t = t0 + pas * fract(sin(dot(FRAGCOORD.xy, vec2(12.9898, 78.233))) * 43758.5453);
	vec3 somme = vec3(0.0);
	float voile = 0.0;
	for (int i = 0; i < 16 && voile < 0.97; i++) {
		vec3 local = o + d * t;
		vec3 p = oeil + regard * t;
		float m = matiere(local, p, true);
		if (m > 0.0) {
			// Plus il y a de matière au-dessus, plus c'est ombré.
			float dessus = matiere(local + vec3(0.0, 0.16, 0.0), p + vec3(0.0, 4.0, 0.0), false);
			float jour = clamp(0.55 + local.y * 0.9 + (m - dessus) * 0.8, 0.0, 1.0);
			float ajout = (1.0 - exp(-m * pas * 0.11 * densite)) * (1.0 - voile);
			somme += mix(bas, haut, jour) * ajout;
			voile += ajout;
		}
		t += pas;
	}
	if (voile < 0.01) discard;
	ALBEDO = mix(somme / voile, lointain, smoothstep(260.0, 700.0, t0));
	ALPHA = voile * (1.0 - smoothstep(520.0, 760.0, t0));
}

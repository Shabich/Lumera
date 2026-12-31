// Les rayons du soleil : on remonte vers lui depuis chaque point ; plus le chemin passe par le ciel,
// plus il y a de lumière. Le décor découpe ainsi des faisceaux. S'ajoute à l'image, sans la recopier.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_test_disabled, depth_draw_never, blend_add, fog_disabled;

uniform sampler2D profondeur : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec2 astre;                      // où se trouve le soleil à l'écran
uniform float force = 0.0;
uniform vec3 teinte : source_color = vec3(1.0, 0.78, 0.45);

void vertex() {
	POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

void fragment() {
	vec2 ecart = astre - SCREEN_UV;
	vec2 rond = ecart * vec2(VIEWPORT_SIZE.x / VIEWPORT_SIZE.y, 1.0);
	float pres = exp(-dot(rond, rond) * 2.2);
	if (pres * force < 0.01) discard;
	float depart = fract(52.98 * fract(dot(FRAGCOORD.xy, vec2(0.0671, 0.0058))));
	vec2 pas = ecart / 20.0;
	vec2 p = SCREEN_UV + pas * depart;
	float lumiere = 0.0, poids = 1.0, total = 0.0;
	for (int i = 0; i < 20; i++) {
		// Profondeur nulle : rien devant le ciel.
		lumiere += step(textureLod(profondeur, clamp(p, vec2(0.001), vec2(0.999)), 0.0).r, 0.0000001) * poids;
		total += poids;
		poids *= 0.93;
		p += pas;
	}
	ALBEDO = teinte * (lumiere / total) * pres * force;
}

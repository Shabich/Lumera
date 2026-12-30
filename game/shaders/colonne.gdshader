// La colonne de lumière d'un sanctuaire : visible de très loin, sans lumière ni brume à calculer.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_back, fog_disabled, shadows_disabled;

uniform vec3 teinte : source_color;
uniform float force = 0.8;
uniform float bas = 0.0;
uniform float hauteur = 500.0;

varying float monte;

void vertex() {
	monte = clamp(((MODEL_MATRIX * vec4(VERTEX, 1.0)).y - bas) / hauteur, 0.0, 1.0);
}

void fragment() {
	// Le cœur est dense, le bord se fond : la colonne n'a pas d'arête.
	float face = clamp(abs(dot(normalize(NORMAL), normalize(VIEW))), 0.0, 1.0);
	float doux = pow(face, 2.0);
	// Des ondes lentes qui montent.
	float onde = 0.85 + 0.15 * sin(monte * 90.0 - TIME * 1.4);
	ALBEDO = mix(teinte, vec3(1.0, 0.95, 0.82), doux * 0.45);
	ALPHA = force * doux * onde * (1.0 - smoothstep(0.45, 1.0, monte)) * smoothstep(0.0, 0.015, monte);
}

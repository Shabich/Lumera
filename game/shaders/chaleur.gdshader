// L'air qui tremble au-dessus des sols brûlants : une bande sous l'horizon ondule.
shader_type canvas_item;

uniform sampler2D ecran : hint_screen_texture, filter_linear, repeat_disable;
uniform float force = 0.0;
uniform float horizon = 0.5;     // hauteur de l'horizon à l'écran (0 en haut)

void fragment() {
	float sous = SCREEN_UV.y - horizon;
	float bande = smoothstep(-0.03, 0.02, sous) * (1.0 - smoothstep(0.05, 0.17, sous));
	vec2 uv = SCREEN_UV;
	float a = bande * force;
	uv.x += sin(uv.y * 190.0 - TIME * 7.0 + sin(uv.x * 23.0 + TIME * 1.7) * 2.0) * 0.0016 * a;
	uv.y += sin(uv.x * 140.0 + TIME * 5.0 + sin(uv.y * 61.0) * 2.0) * 0.0011 * a;
	COLOR = vec4(textureLod(ecran, uv, 0.0).rgb, step(0.001, a));
}

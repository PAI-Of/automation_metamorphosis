shader_type canvas_item;

uniform vec4 vignette_color : source_color = vec4(0.9569, 0.5098, 0.1020, 0.5);

uniform float intensity = 0.25;
uniform float radius = 0.65;
uniform float softness = 0.4;

void fragment() {
	vec2 uv = SCREEN_UV;
	
	float dist = distance(uv, vec2(0.5));

	float vignette = smoothstep(
		radius - softness,
		radius,
		dist
	);

	float alpha = vignette * intensity;

	COLOR = vec4(
		vignette_color.rgb,
		alpha
	);
}

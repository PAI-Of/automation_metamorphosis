shader_type spatial;

render_mode blend_mix, depth_draw_opaque, 
	cull_back, diffuse_lambert, specular_disabled;

uniform vec4 ghost_color : source_color = vec4(0.15, 0.55, 1.0, 0.4);

uniform float emission_strength = 0.35;

void fragment() {
	ALBEDO = ghost_color.rgb;
	ALPHA = ghost_color.a;

	EMISSION = ghost_color.rgb * emission_strength;
	ROUGHNESS = 1.0;
}

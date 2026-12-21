shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, specular_schlick_ggx;

uniform sampler2D depth_texture : hint_depth_texture, repeat_disable, filter_linear_mipmap;

group_uniforms colors;
uniform vec4 shallow_color : source_color = vec4(0.28, 0.65, 0.66, 0.46);
uniform vec4 deep_color : source_color = vec4(0.07, 0.24, 0.36, 0.88);
uniform vec4 fresnel_color : source_color = vec4(0.64, 0.80, 0.84, 1.0);
uniform vec4 edge_color : source_color = vec4(0.80, 0.92, 0.93, 1.0);
uniform float depth_fade : hint_range(0.05, 6.0) = 1.15;
uniform float edge_fade : hint_range(0.01, 0.5) = 0.06;

group_uniforms waves;
uniform float wave_speed : hint_range(0.0, 2.0) = 0.35;
uniform float wave_height : hint_range(0.0, 0.25) = 0.044;
uniform float wave_frequency : hint_range(0.2, 8.0) = 2.0;
uniform float ripple_scale : hint_range(0.2, 8.0) = 2.2;
uniform float ripple_strength : hint_range(0.0, 0.25) = 0.035;

group_uniforms style;
uniform float facet_strength : hint_range(0.0, 1.0) = 0.58;
uniform float edge_width : hint_range(0.0, 1.0) = 0.26;
uniform float edge_strength : hint_range(0.0, 1.0) = 0.45;
uniform float shimmer_strength : hint_range(0.0, 0.3) = 0.08;

group_uniforms surface;
uniform float fresnel_power : hint_range(1.0, 8.0) = 3.4;
uniform float fresnel_strength : hint_range(0.0, 1.0) = 0.42;
uniform float roughness : hint_range(0.0, 1.0) = 0.30;
uniform float specular : hint_range(0.0, 1.0) = 0.22;

varying vec3 v_world_pos;
varying vec3 v_smooth_normal_ws;

vec3 sample_wave(vec2 xz, float t) {
	float f = wave_frequency;

	vec2 d1 = normalize(vec2(0.86, 0.51));
	vec2 d2 = normalize(vec2(-0.42, 0.91));
	vec2 d3 = normalize(vec2(0.24, -0.97));

	float p1 = dot(xz, d1) * f + t;
	float p2 = dot(xz, d2) * (f * 1.37) - t * 0.82;
	float p3 = dot(xz, d3) * (f * 0.78) + t * 0.61;

	float w1 = 0.50;
	float w2 = 0.32;
	float w3 = 0.18;

	float h = (sin(p1) * w1 + sin(p2) * w2 + sin(p3) * w3) * wave_height;

	float c1 = cos(p1) * (f * w1);
	float c2 = cos(p2) * (f * 1.37 * w2);
	float c3 = cos(p3) * (f * 0.78 * w3);

	vec2 grad = (d1 * c1 + d2 * c2 + d3 * c3) * wave_height;
	return vec3(h, grad.x, grad.y);
}

vec2 sample_soft_ripple(vec2 xz, float t) {
	vec2 p = xz * ripple_scale;
	float rx = sin(p.x * 1.13 + p.y * 0.71 + t * 0.85)
		+ sin(p.x * -0.62 + p.y * 1.49 - t * 0.63) * 0.6;
	float rz = cos(p.x * 0.79 - p.y * 1.21 + t * 0.74)
		+ cos(p.x * -1.31 - p.y * 0.58 + t * 0.52) * 0.6;
	return vec2(rx, rz) * 0.5;
}

float get_scene_depth(vec2 screen_uv, mat4 inv_proj) {
	float raw_depth = texture(depth_texture, screen_uv).r;
	vec3 ndc = vec3(screen_uv * 2.0 - 1.0, raw_depth);
	#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	ndc.z = raw_depth * 2.0 - 1.0;
	#endif
	vec4 view_pos = inv_proj * vec4(ndc, 1.0);
	if (abs(view_pos.w) < 0.0001) {
		return 100.0;
	}
	view_pos.xyz /= view_pos.w;
	return -view_pos.z;
}

void vertex() {
	float t = TIME * wave_speed;
	vec3 world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 w = sample_wave(world_pos.xz, t);

	world_pos.y += w.x;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(world_pos, 1.0)).xyz;

	vec3 smooth_n = normalize(vec3(-w.y, 1.0, -w.z));
	v_smooth_normal_ws = smooth_n;
	v_world_pos = world_pos;

	NORMAL = normalize(transpose(mat3(MODEL_MATRIX)) * smooth_n);
}

void fragment() {
	float t = TIME * wave_speed;

	vec3 smooth_n_vs = normalize((VIEW_MATRIX * vec4(v_smooth_normal_ws, 0.0)).xyz);

	vec3 flat_n_vs = normalize(cross(dFdx(VERTEX), dFdy(VERTEX)));
	if (dot(flat_n_vs, NORMAL) < 0.0) {
		flat_n_vs = -flat_n_vs;
	}

	vec3 n_vs = normalize(mix(smooth_n_vs, flat_n_vs, facet_strength));

	vec2 rip = sample_soft_ripple(v_world_pos.xz, t);
	vec3 rip_delta_ws = vec3(rip.x * ripple_strength, 0.0, rip.y * ripple_strength);
	vec3 rip_delta_vs = (VIEW_MATRIX * vec4(rip_delta_ws, 0.0)).xyz;
	n_vs = normalize(n_vs + rip_delta_vs);

	NORMAL = n_vs;

	float scene_depth = get_scene_depth(SCREEN_UV, INV_PROJECTION_MATRIX);
	float water_depth = -VERTEX.z;
	float depth_diff = clamp(scene_depth - water_depth, 0.0, 100.0);

	float depth_factor = 1.0 - exp(-depth_diff * depth_fade);
	vec3 color = mix(shallow_color.rgb, deep_color.rgb, depth_factor);
	float alpha = mix(shallow_color.a, deep_color.a, depth_factor);

	float s1 = sin(v_world_pos.x * 1.9 + v_world_pos.z * 1.3 + t * 0.9);
	float s2 = sin(v_world_pos.x * -1.4 + v_world_pos.z * 2.1 - t * 0.7);
	float shimmer = smoothstep(0.15, 0.95, 0.5 + 0.5 * (s1 * s2));
	color += fresnel_color.rgb * shimmer * shimmer_strength * (1.0 - depth_factor * 0.5);

	float edge_wave = sin(v_world_pos.x * 2.7 + t * 1.05) * cos(v_world_pos.z * 2.3 - t * 0.85) * 0.025;
	float edge_band = 1.0 - smoothstep(0.0, max(0.001, edge_width + edge_wave), depth_diff);
	float edge_mask = edge_band * smoothstep(0.0, 0.025, depth_diff) * edge_strength;
	color = mix(color, edge_color.rgb, edge_mask);
	alpha = mix(alpha, max(alpha, 0.72), edge_mask);

	float ndotv = clamp(dot(NORMAL, normalize(VIEW)), 0.0, 1.0);
	float fresnel = pow(1.0 - ndotv, fresnel_power) * fresnel_strength;
	color = mix(color, fresnel_color.rgb, fresnel);
	alpha = clamp(alpha + fresnel * 0.22, 0.0, 0.95);

	alpha *= smoothstep(0.0, edge_fade, depth_diff);

	ALBEDO = color;
	ALPHA = alpha;
	ROUGHNESS = roughness;
	SPECULAR = specular;
	METALLIC = 0.0;
}

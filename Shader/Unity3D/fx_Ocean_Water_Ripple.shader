// Made with Amplify Shader Editor v1.9.1.5
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "_TA_shader/Ocean_Water_Ripple"
{
	Properties
	{
		_WaveStretch("Wave Stretch", Vector) = (0.15,0.15,0,0)
		_WaveTile("Wave Tile", Float) = 1
		_WaveSpeed("Wave Speed", Float) = 1
		_WaterColour("Water Colour", Color) = (0.2338021,0.5382075,0.6981132,0)
		_RippleUcenter("Ripple U center", Float) = 5
		_RippleVcenter("Ripple V center", Float) = 0.5
		_RippleDensity("Ripple Density", Float) = 0
		_RippleFrequency("Ripple Frequency", Float) = 2
		_RippleEffectRadius("Ripple Effect Radius", Range( 0.1 , 20)) = 1
		_RippleEdgeBlend("Ripple Edge Blend", Range( 0.01 , 0.9)) = 0.5
		_RippleAmplitude("Ripple Amplitude", Float) = 0
		_TopColour("Top Colour", Color) = (0.2826183,0.6851085,0.8207547,1)
		_EdgeDistance("Edge Distance", Float) = 1
		_EdgePower("Edge Power", Range( 0 , 1)) = 1
		_EdgeFoamTile("Edge Foam Tile", Float) = 1
		_NormalMap("Normal Map", 2D) = "white" {}
		_NormalSpeed("Normal Speed", Float) = 1
		_NormalTile("Normal Tile", Float) = 1
		_NormalStrength("Normal Strength", Range( 0 , 1)) = 1
		_SeaFoam("Sea Foam", 2D) = "white" {}
		_SeaFoamTile("Sea Foam Tile", Float) = 1
		_RefractAmount("Refract Amount", Float) = 0.1
		_Depth("Depth", Float) = -4
		_Smoothness("Smoothness", Range( 0 , 1)) = 0
		_Metallic("Metallic", Range( 0 , 1)) = 0
		_Alpha_texture("Alpha_texture", 2D) = "white" {}
		[HideInInspector] _texcoord( "", 2D ) = "white" {}
		[HideInInspector] __dirty( "", Int ) = 1
	}

	SubShader
	{
		Tags{ "RenderType" = "Transparent"  "Queue" = "Transparent+0" "IgnoreProjector" = "True" "IsEmissive" = "true"  }
		Cull Off
		GrabPass{ }
		CGPROGRAM
		#include "UnityShaderVariables.cginc"
		#include "UnityStandardUtils.cginc"
		#include "UnityCG.cginc"
		#pragma target 3.0
		#if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
		#define ASE_DECLARE_SCREENSPACE_TEXTURE(tex) UNITY_DECLARE_SCREENSPACE_TEXTURE(tex);
		#else
		#define ASE_DECLARE_SCREENSPACE_TEXTURE(tex) UNITY_DECLARE_SCREENSPACE_TEXTURE(tex)
		#endif
		#pragma exclude_renderers xboxseries playstation switch 
		#pragma surface surf Standard alpha:fade keepalpha noshadow vertex:vertexDataFunc 
		struct Input
		{
			float3 worldPos;
			float4 screenPos;
			float2 uv_texcoord;
		};

		uniform float _RippleEffectRadius;
		uniform float _RippleEdgeBlend;
		uniform float _RippleUcenter;
		uniform float _RippleVcenter;
		uniform float _RippleAmplitude;
		uniform float _RippleDensity;
		uniform float _RippleFrequency;
		uniform sampler2D _NormalMap;
		uniform float _NormalSpeed;
		uniform float _NormalTile;
		uniform float _NormalStrength;
		uniform float4 _WaterColour;
		uniform float4 _TopColour;
		uniform sampler2D _SeaFoam;
		uniform float _SeaFoamTile;
		uniform float _WaveSpeed;
		uniform float2 _WaveStretch;
		uniform float _WaveTile;
		ASE_DECLARE_SCREENSPACE_TEXTURE( _GrabTexture )
		uniform float _RefractAmount;
		UNITY_DECLARE_DEPTH_TEXTURE( _CameraDepthTexture );
		uniform float4 _CameraDepthTexture_TexelSize;
		uniform float _Depth;
		uniform float _EdgeDistance;
		uniform float _EdgeFoamTile;
		uniform float _EdgePower;
		uniform float _Metallic;
		uniform float _Smoothness;
		uniform sampler2D _Alpha_texture;
		uniform float4 _Alpha_texture_ST;


		float3 mod2D289( float3 x ) { return x - floor( x * ( 1.0 / 289.0 ) ) * 289.0; }

		float2 mod2D289( float2 x ) { return x - floor( x * ( 1.0 / 289.0 ) ) * 289.0; }

		float3 permute( float3 x ) { return mod2D289( ( ( x * 34.0 ) + 1.0 ) * x ); }

		float snoise( float2 v )
		{
			const float4 C = float4( 0.211324865405187, 0.366025403784439, -0.577350269189626, 0.024390243902439 );
			float2 i = floor( v + dot( v, C.yy ) );
			float2 x0 = v - i + dot( i, C.xx );
			float2 i1;
			i1 = ( x0.x > x0.y ) ? float2( 1.0, 0.0 ) : float2( 0.0, 1.0 );
			float4 x12 = x0.xyxy + C.xxzz;
			x12.xy -= i1;
			i = mod2D289( i );
			float3 p = permute( permute( i.y + float3( 0.0, i1.y, 1.0 ) ) + i.x + float3( 0.0, i1.x, 1.0 ) );
			float3 m = max( 0.5 - float3( dot( x0, x0 ), dot( x12.xy, x12.xy ), dot( x12.zw, x12.zw ) ), 0.0 );
			m = m * m;
			m = m * m;
			float3 x = 2.0 * frac( p * C.www ) - 1.0;
			float3 h = abs( x ) - 0.5;
			float3 ox = floor( x + 0.5 );
			float3 a0 = x - ox;
			m *= 1.79284291400159 - 0.85373472095314 * ( a0 * a0 + h * h );
			float3 g;
			g.x = a0.x * x0.x + h.x * x0.y;
			g.yz = a0.yz * x12.xz + h.yz * x12.yw;
			return 130.0 * dot( m, g );
		}


		inline float4 ASE_ComputeGrabScreenPos( float4 pos )
		{
			#if UNITY_UV_STARTS_AT_TOP
			float scale = -1.0;
			#else
			float scale = 1.0;
			#endif
			float4 o = pos;
			o.y = pos.w * 0.5f;
			o.y = ( pos.y - o.y ) * _ProjectionParams.x * scale + o.y;
			return o;
		}


		void vertexDataFunc( inout appdata_full v, out Input o )
		{
			UNITY_INITIALIZE_OUTPUT( Input, o );
			float2 appendResult146 = (float2(_RippleUcenter , _RippleVcenter));
			float4 ase_vertex4Pos = v.vertex;
			float Ripple_vertex154 = length( ( float4( appendResult146, 0.0 , 0.0 ) - ase_vertex4Pos ) );
			float smoothstepResult169 = smoothstep( _RippleEffectRadius , ( _RippleEffectRadius * _RippleEdgeBlend ) , Ripple_vertex154);
			float3 ase_vertexNormal = v.normal.xyz;
			v.vertex.xyz += ( float4( ( ( smoothstepResult169 * ( _RippleAmplitude * sin( ( ( ( _RippleDensity * 6.28 ) * Ripple_vertex154 ) + ( ( _RippleFrequency * -6.28 ) * _Time.y ) ) ) ) ) * ase_vertexNormal ) , 0.0 ) + ase_vertex4Pos ).xyz;
			v.vertex.w = 1;
		}

		void surf( Input i , inout SurfaceOutputStandard o )
		{
			float3 ase_worldPos = i.worldPos;
			float4 appendResult10 = (float4(ase_worldPos.x , ase_worldPos.z , 0.0 , 0.0));
			float4 WorldSpaceTile11 = appendResult10;
			float4 temp_output_74_0 = ( WorldSpaceTile11 / 10.0 );
			float2 panner61 = ( 1.0 * _Time.y * ( float2( 1,0 ) * _NormalSpeed ) + ( temp_output_74_0 * _NormalTile ).xy);
			float2 panner62 = ( 1.0 * _Time.y * ( float2( -1,0 ) * ( _NormalSpeed * 3.0 ) ) + ( temp_output_74_0 * ( _NormalTile * 5.0 ) ).xy);
			float3 Normals71 = BlendNormals( UnpackScaleNormal( tex2D( _NormalMap, panner61 ), _NormalStrength ) , UnpackScaleNormal( tex2D( _NormalMap, panner62 ), _NormalStrength ) );
			o.Normal = Normals71;
			float2 panner95 = ( 1.0 * _Time.y * float2( 0.04,-0.03 ) + ( WorldSpaceTile11 * 0.03 ).xy);
			float simplePerlin2D94 = snoise( panner95 );
			float clampResult101 = clamp( ( tex2D( _SeaFoam, ( ( WorldSpaceTile11 / 10.0 ) * _SeaFoamTile ).xy ).r * simplePerlin2D94 ) , 0.0 , 1.0 );
			float SeaFoam91 = clampResult101;
			float temp_output_7_0 = ( _Time.y * _WaveSpeed );
			float2 _WaveDirection = float2(-1,0);
			float4 WaveTileUV21 = ( ( WorldSpaceTile11 * float4( _WaveStretch, 0.0 , 0.0 ) ) * _WaveTile );
			float2 panner3 = ( temp_output_7_0 * _WaveDirection + WaveTileUV21.xy);
			float simplePerlin2D1 = snoise( panner3 );
			float2 panner23 = ( temp_output_7_0 * _WaveDirection + ( WaveTileUV21 * float4( 0.1,0.1,0,0 ) ).xy);
			float simplePerlin2D24 = snoise( panner23 );
			float temp_output_26_0 = ( simplePerlin2D1 + simplePerlin2D24 );
			float WavePattern28 = temp_output_26_0;
			float clampResult41 = clamp( WavePattern28 , 0.0 , 1.0 );
			float4 lerpResult39 = lerp( _WaterColour , ( _TopColour + SeaFoam91 ) , clampResult41);
			float4 Albedo42 = lerpResult39;
			float4 ase_screenPos = float4( i.screenPos.xyz , i.screenPos.w + 0.00000000001 );
			float4 ase_grabScreenPos = ASE_ComputeGrabScreenPos( ase_screenPos );
			float4 ase_grabScreenPosNorm = ase_grabScreenPos / ase_grabScreenPos.w;
			float4 screenColor109 = UNITY_SAMPLE_SCREENSPACE_TEXTURE(_GrabTexture,( float3( (ase_grabScreenPosNorm).xy ,  0.0 ) + ( _RefractAmount * Normals71 ) ).xy);
			float4 clampResult110 = clamp( screenColor109 , float4( 0,0,0,0 ) , float4( 1,1,1,0 ) );
			float4 refraction111 = clampResult110;
			float4 ase_screenPosNorm = ase_screenPos / ase_screenPos.w;
			ase_screenPosNorm.z = ( UNITY_NEAR_CLIP_VALUE >= 0 ) ? ase_screenPosNorm.z : ase_screenPosNorm.z * 0.5 + 0.5;
			float screenDepth115 = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture, ase_screenPosNorm.xy ));
			float distanceDepth115 = abs( ( screenDepth115 - LinearEyeDepth( ase_screenPosNorm.z ) ) / ( _Depth ) );
			float clampResult117 = clamp( ( 1.0 - distanceDepth115 ) , 0.0 , 1.0 );
			float Depth118 = clampResult117;
			float4 lerpResult119 = lerp( Albedo42 , refraction111 , Depth118);
			o.Albedo = lerpResult119.rgb;
			float screenDepth45 = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture, ase_screenPosNorm.xy ));
			float distanceDepth45 = abs( ( screenDepth45 - LinearEyeDepth( ase_screenPosNorm.z ) ) / ( _EdgeDistance ) );
			float4 clampResult52 = clamp( ( ( ( 1.0 - distanceDepth45 ) + tex2D( _SeaFoam, ( ( WorldSpaceTile11 / 10.0 ) * _EdgeFoamTile ).xy ) ) * _EdgePower ) , float4( 0,0,0,0 ) , float4( 1,1,1,0 ) );
			float4 Edge50 = clampResult52;
			o.Emission = Edge50.rgb;
			o.Metallic = _Metallic;
			o.Smoothness = _Smoothness;
			float2 uv_Alpha_texture = i.uv_texcoord * _Alpha_texture_ST.xy + _Alpha_texture_ST.zw;
			o.Alpha = tex2D( _Alpha_texture, uv_Alpha_texture ).r;
		}

		ENDCG
	}
	CustomEditor "ASEMaterialInspector"
}
/*ASEBEGIN
Version=19105
Node;AmplifyShaderEditor.CommentaryNode;12;-6394.326,-486.4677;Inherit;False;862.9734;330.7729;Comment;3;9;10;11;World Space UVs;1,1,1,1;0;0
Node;AmplifyShaderEditor.WorldPosInputsNode;9;-6344.326,-437.6644;Float;False;0;4;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3
Node;AmplifyShaderEditor.DynamicAppendNode;10;-6063.276,-408.6946;Inherit;False;FLOAT4;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.CommentaryNode;33;-4812.546,-752.7831;Inherit;False;2524.471;749.6067;Comment;11;15;13;14;17;16;21;19;29;20;30;31;Wave UV's and Height;1,1,1,1;0;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;11;-5780.434,-438.6362;Float;False;WorldSpaceTile;-1;True;1;0;FLOAT4;0,0,0,0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.CommentaryNode;72;-1033.698,-1946.712;Inherit;False;3059.212;1241.526;Comment;21;56;60;54;57;58;59;65;63;61;66;67;62;64;68;55;36;70;69;71;74;75;Normal Map;1,1,1,1;0;0
Node;AmplifyShaderEditor.Vector2Node;15;-4701.298,-449.0559;Float;False;Property;_WaveStretch;Wave Stretch;0;0;Create;True;0;0;0;False;0;False;0.15,0.15;1,1;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.GetLocalVarNode;13;-4762.546,-702.7831;Inherit;False;11;WorldSpaceTile;1;0;OBJECT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.RangedFloatNode;58;-654.9149,-1865.128;Float;False;Property;_NormalTile;Normal Tile;19;0;Create;True;0;0;0;False;0;False;1;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;75;-957.9749,-1606.488;Float;False;Constant;_Float0;Float 0;11;0;Create;True;0;0;0;False;0;False;10;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;56;-983.6982,-1871.739;Inherit;False;11;WorldSpaceTile;1;0;OBJECT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.RangedFloatNode;66;-50.06569,-1489.448;Float;False;Property;_NormalSpeed;Normal Speed;18;0;Create;True;0;0;0;False;0;False;1;0.001;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;14;-4418.5,-574.0662;Inherit;False;2;2;0;FLOAT4;0,0,0,0;False;1;FLOAT2;0,0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.RangedFloatNode;17;-4239.703,-346.4719;Float;False;Property;_WaveTile;Wave Tile;1;0;Create;True;0;0;0;False;0;False;1;5;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;59;-486.2822,-1232.324;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;5;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;16;-4042.853,-575.0317;Inherit;False;2;2;0;FLOAT4;0,0,0,0;False;1;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.Vector2Node;64;-28.93414,-1009.185;Float;False;Constant;_PanD2;PanD2;8;0;Create;True;0;0;0;False;0;False;-1,0;0,0;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.Vector2Node;63;-46.22348,-1823.711;Float;False;Constant;_PanDirection;Pan Direction;8;0;Create;True;0;0;0;False;0;False;1,0;0,0;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.SimpleDivideOpNode;74;-716.3524,-1608.469;Inherit;False;2;0;FLOAT4;0,0,0,0;False;1;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.CommentaryNode;102;-6074.062,-1907.997;Inherit;False;2175.535;893.244;Comment;13;86;89;88;87;90;96;95;94;97;100;85;101;91;Sea Foam;1,1,1,1;0;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;67;216.9606,-1301.185;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;3;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;68;409.0655,-989.9752;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RangedFloatNode;145;-4257.482,1381.721;Inherit;False;Property;_RippleVcenter;Ripple V center;6;0;Create;True;0;0;0;False;0;False;0.5;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;86;-6024.062,-1857.997;Inherit;False;11;WorldSpaceTile;1;0;OBJECT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.RangedFloatNode;144;-4256.531,1298.422;Inherit;False;Property;_RippleUcenter;Ripple U center;5;0;Create;True;0;0;0;False;0;False;5;6;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;21;-3765.087,-572.7357;Float;False;WaveTileUV;-1;True;1;0;FLOAT4;0,0,0,0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.RangedFloatNode;89;-5976.316,-1626.424;Float;False;Constant;_Float3;Float 3;12;0;Create;True;0;0;0;False;0;False;10;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;60;-212.285,-1240.246;Inherit;False;2;2;0;FLOAT4;0,0,0,0;False;1;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.RangedFloatNode;97;-5895.409,-1272.753;Float;False;Constant;_FoamMask;Foam Mask;14;0;Create;True;0;0;0;False;0;False;0.03;2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;34;-4764.861,212.307;Inherit;False;1912.977;1085.222;Comment;13;27;8;6;25;22;5;7;3;23;1;24;26;28;Wave Pattern;1,1,1,1;0;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;57;-315.4421,-1817.097;Inherit;False;2;2;0;FLOAT4;0,0,0,0;False;1;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;65;263.0657,-1794.896;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.PosVertexDataNode;147;-4374.001,1531.896;Inherit;True;1;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RangedFloatNode;70;650.2863,-1540.628;Float;False;Property;_NormalStrength;Normal Strength;20;0;Create;True;0;0;0;False;0;False;1;1;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.DynamicAppendNode;146;-4019.362,1289.703;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleTimeNode;6;-4709.467,768.571;Inherit;False;1;0;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.PannerNode;61;547.3814,-1896.712;Inherit;False;3;0;FLOAT2;0,0;False;2;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleDivideOpNode;87;-5675.94,-1804.909;Inherit;False;2;0;FLOAT4;0,0,0,0;False;1;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.PannerNode;62;691.4605,-1166.711;Inherit;False;3;0;FLOAT2;0,0;False;2;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;96;-5626.904,-1276.431;Inherit;False;2;2;0;FLOAT4;0,0,0,0;False;1;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.RangedFloatNode;8;-4714.861,996.6224;Float;False;Property;_WaveSpeed;Wave Speed;2;0;Create;True;0;0;0;False;0;False;1;0.6;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.TexturePropertyNode;54;-842.9803,-1345.258;Float;True;Property;_NormalMap;Normal Map;17;0;Create;True;0;0;0;False;0;False;None;7a8404ad0cd95a549a84df22ac7767a5;True;white;Auto;Texture2D;-1;0;2;SAMPLER2D;0;SAMPLERSTATE;1
Node;AmplifyShaderEditor.GetLocalVarNode;27;-4482.18,1067.529;Inherit;False;21;WaveTileUV;1;0;OBJECT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.CommentaryNode;84;-6011.503,-2855.998;Inherit;False;1656.554;743.377;Comment;8;78;82;80;79;81;77;76;83;Edge Foam;1,1,1,1;0;0
Node;AmplifyShaderEditor.RangedFloatNode;88;-5646.894,-1578.383;Float;False;Property;_SeaFoamTile;Sea Foam Tile;22;0;Create;True;0;0;0;False;0;False;1;0.05;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.PannerNode;95;-5331.765,-1295.901;Inherit;False;3;0;FLOAT2;0,0;False;2;FLOAT2;0.04,-0.03;False;1;FLOAT;1;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;7;-4412.798,786.551;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;25;-4237.01,1038.839;Inherit;False;2;2;0;FLOAT4;0,0,0,0;False;1;FLOAT4;0.1,0.1,0,0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.SamplerNode;36;1009.731,-1719.457;Inherit;True;Property;_TextureSample0;Texture Sample 0;3;0;Create;True;0;0;0;False;0;False;-1;None;None;True;0;False;white;Auto;True;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.TexturePropertyNode;76;-5375.339,-2809.814;Float;True;Property;_SeaFoam;Sea Foam;21;0;Create;True;0;0;0;False;0;False;None;13ad46833c2ebc342bc2b4af7a1c49e2;False;white;Auto;Texture2D;-1;0;2;SAMPLER2D;0;SAMPLERSTATE;1
Node;AmplifyShaderEditor.SamplerNode;55;1015.844,-1406.453;Inherit;True;Property;_TextureSample1;Texture Sample 1;3;0;Create;True;0;0;0;False;0;False;-1;None;None;True;0;False;white;Auto;True;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.Vector2Node;5;-4712.158,468.8143;Float;False;Constant;_WaveDirection;Wave Direction;0;0;Create;True;0;0;0;False;0;False;-1,0;0,0;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;90;-5414.109,-1794.482;Inherit;False;2;2;0;FLOAT4;0,0,0,0;False;1;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.GetLocalVarNode;22;-4710.752,262.307;Inherit;False;21;WaveTileUV;1;0;OBJECT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.SimpleSubtractOpNode;148;-3827.585,1299.225;Inherit;True;2;0;FLOAT2;0,0;False;1;FLOAT4;0,0,0,0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.PannerNode;3;-4022.059,425.2659;Inherit;False;3;0;FLOAT2;0,0;False;2;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT2;0
Node;AmplifyShaderEditor.CommentaryNode;150;-2485.276,1706.688;Inherit;False;631.9948;348.4493;Comment;4;161;158;155;152;;1,1,1,1;0;0
Node;AmplifyShaderEditor.NoiseGeneratorNode;94;-5011.143,-1307.695;Inherit;False;Simplex2D;False;False;2;0;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;85;-5111.765,-1844.424;Inherit;True;Property;_TextureSample3;Texture Sample 3;13;0;Create;True;0;0;0;False;0;False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.BlendNormalsNode;69;1417.163,-1565.95;Inherit;False;0;3;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;2;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.PannerNode;23;-4006.708,769.2191;Inherit;False;3;0;FLOAT2;0,0;False;2;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT2;0
Node;AmplifyShaderEditor.LengthOpNode;149;-3456.1,1302.15;Inherit;True;1;0;FLOAT4;0,0,0,0;False;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;151;-2461.31,1198.32;Inherit;False;682.0031;369.7963;Comment;4;159;157;156;153;Ripple Density;1,1,1,1;0;0
Node;AmplifyShaderEditor.RangedFloatNode;152;-2435.276,1756.688;Inherit;False;Property;_RippleFrequency;Ripple Frequency;8;0;Create;True;0;0;0;False;0;False;2;2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;78;-5961.503,-2611.67;Inherit;False;11;WorldSpaceTile;1;0;OBJECT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.CommentaryNode;114;-747.066,-2980.731;Inherit;False;1787.489;741.2656;Comment;9;105;103;107;106;104;108;109;110;111;Refraction;1,1,1,1;0;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;100;-4692.694,-1550.102;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.NoiseGeneratorNode;24;-3695.236,763.9899;Inherit;False;Simplex2D;False;False;2;0;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;154;-3087.328,1298.647;Inherit;False;Ripple_vertex;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;53;-5332.461,-3692.933;Inherit;False;2217.318;583.2919;Comment;7;50;52;48;47;49;45;46;Edge;1,1,1,1;0;0
Node;AmplifyShaderEditor.NoiseGeneratorNode;1;-3696.847,423.9471;Inherit;False;Simplex2D;False;False;2;0;FLOAT2;0,0;False;1;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;82;-5936.819,-2418.661;Float;False;Constant;_Float1;Float 1;12;0;Create;True;0;0;0;False;0;False;10;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;153;-2411.311,1248.32;Inherit;False;Property;_RippleDensity;Ripple Density;7;0;Create;True;0;0;0;False;0;False;0;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;71;1782.514,-1553.29;Float;False;Normals;-1;True;1;0;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;157;-2201.307,1277.116;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;6.28;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;46;-5279.423,-3627.742;Float;False;Property;_EdgeDistance;Edge Distance;13;0;Create;True;0;0;0;False;0;False;1;10;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.ClampOpNode;101;-4440.927,-1577.734;Inherit;False;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;105;-659.3775,-2724.932;Float;False;Property;_RefractAmount;Refract Amount;23;0;Create;True;0;0;0;False;0;False;0.1;0.5;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.TimeNode;158;-2254.152,1872.137;Inherit;False;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RangedFloatNode;80;-5607.397,-2370.62;Float;False;Property;_EdgeFoamTile;Edge Foam Tile;15;0;Create;True;0;0;0;False;0;False;1;0.6;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleDivideOpNode;81;-5636.443,-2597.146;Inherit;False;2;0;FLOAT4;0,0,0,0;False;1;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.GetLocalVarNode;156;-2418.594,1357.896;Inherit;True;154;Ripple_vertex;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.GrabScreenPosition;103;-697.066,-2930.731;Inherit;False;0;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.GetLocalVarNode;107;-661.4674,-2469.466;Inherit;False;71;Normals;1;0;OBJECT;0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.SimpleAddOpNode;26;-3390.573,618.3509;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;155;-2196.266,1758.251;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;-6.28;False;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;124;-713.3623,-3575.144;Inherit;False;1278.26;332.4771;Comment;5;116;115;123;118;117;Depth;1,1,1,1;0;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;28;-3094.886,613.1107;Float;False;WavePattern;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;116;-663.3623,-3525.144;Float;False;Property;_Depth;Depth;24;0;Create;True;0;0;0;False;0;False;-4;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;79;-5374.612,-2586.719;Inherit;False;2;2;0;FLOAT4;0,0,0,0;False;1;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.CommentaryNode;160;-1707.284,1720.252;Inherit;False;724.5076;406.2406;Comment;4;170;167;166;164;Ripple Amplitude;1,1,1,1;0;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;91;-4141.527,-1615.257;Float;False;SeaFoam;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;161;-2015.282,1770.072;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.DepthFade;45;-4997.263,-3605.656;Inherit;False;True;False;True;2;1;FLOAT3;0,0,0;False;0;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;159;-2014.307,1314.116;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;106;-336.7064,-2666.433;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.CommentaryNode;44;-3018.242,-1973.88;Inherit;False;1485.792;1071.888;Comment;8;42;39;37;38;41;40;92;93;Albedo;1,1,1,1;0;0
Node;AmplifyShaderEditor.ComponentMaskNode;104;-357.0748,-2923.167;Inherit;False;True;True;False;False;1;0;FLOAT4;0,0,0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.GetLocalVarNode;93;-2922.232,-1544.798;Inherit;False;91;SeaFoam;1;0;OBJECT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.ColorNode;38;-2953.535,-1741.238;Float;False;Property;_TopColour;Top Colour;12;0;Create;True;0;0;0;False;0;False;0.2826183,0.6851085,0.8207547,1;0.7971698,0.9512795,1,1;True;0;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SamplerNode;77;-5014.128,-2676.185;Inherit;True;Property;_TextureSample2;Texture Sample 2;12;0;Create;True;0;0;0;False;0;False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.DepthFade;115;-425.1383,-3522.497;Inherit;False;True;False;True;2;1;FLOAT3;0,0,0;False;0;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;162;-1687.689,1381.145;Inherit;False;Property;_RippleEdgeBlend;Ripple Edge Blend;10;0;Create;True;0;0;0;False;0;False;0.5;0.594;0.01;0.9;0;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;40;-2915.676,-1255.262;Inherit;False;28;WavePattern;1;0;OBJECT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;163;-1679.289,1107.145;Inherit;False;Property;_RippleEffectRadius;Ripple Effect Radius;9;0;Create;True;0;0;0;False;0;False;1;3.45;0.1;20;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;164;-1657.284,1872.493;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;108;-17.16449,-2751.033;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.OneMinusNode;47;-4581.157,-3557.594;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;166;-1414.776,1769.252;Inherit;False;Property;_RippleAmplitude;Ripple Amplitude;11;0;Create;True;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;49;-4286.412,-3575.551;Float;False;Property;_EdgePower;Edge Power;14;0;Create;True;0;0;0;False;0;False;1;0.857;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.SinOpNode;167;-1426.211,1880.331;Inherit;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;168;-1390.882,1362.594;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.ScreenColorNode;109;268.1536,-2748.909;Float;False;Global;_GrabScreen0;Grab Screen 0;15;0;Create;True;0;0;0;False;0;False;Object;-1;False;False;False;False;2;0;FLOAT2;0,0;False;1;FLOAT;0;False;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.OneMinusNode;123;-128.1833,-3505.617;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;83;-4577.797,-2802.959;Inherit;False;2;2;0;FLOAT;0;False;1;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.ColorNode;37;-2962.446,-1929.395;Float;False;Property;_WaterColour;Water Colour;4;0;Create;True;0;0;0;False;0;False;0.2338021,0.5382075,0.6981132,0;0.2028302,0.7856202,1,0;True;0;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.GetLocalVarNode;165;-1400.313,1034.941;Inherit;True;154;Ripple_vertex;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;92;-2643.975,-1658.778;Inherit;False;2;2;0;COLOR;0,0,0,0;False;1;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.ClampOpNode;41;-2626.449,-1328.663;Inherit;False;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.ClampOpNode;117;81.63695,-3495.667;Inherit;False;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.ClampOpNode;110;498.317,-2739.364;Inherit;False;3;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;2;COLOR;1,1,1,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SmoothstepOpNode;169;-1152.182,1234.894;Inherit;True;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.LerpOp;39;-2363.791,-1820.65;Inherit;False;3;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;2;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;48;-3882.132,-3611.138;Inherit;False;2;2;0;COLOR;0,0,0,0;False;1;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;170;-1243.776,1846.552;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;172;-779.0565,1210.081;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;118;321.8977,-3505.173;Float;False;Depth;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.ClampOpNode;52;-3641.372,-3606.136;Inherit;False;3;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;2;COLOR;1,1,1,0;False;1;COLOR;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;111;795.4234,-2751.03;Float;False;refraction;-1;True;1;0;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.NormalVertexDataNode;171;-786.9974,1435.409;Inherit;True;0;5;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RegisterLocalVarNode;42;-2047.247,-1818.994;Float;False;Albedo;-1;True;1;0;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;177;-313.7789,865.1025;Inherit;False;0;176;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RegisterLocalVarNode;50;-3364.199,-3619.661;Float;False;Edge;-1;True;1;0;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;173;-530.7823,1409.989;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.CommentaryNode;131;-2123.667,52.04555;Inherit;False;1097.959;866.2921;Comment;6;130;18;128;126;127;178;Tesselation;1,1,1,1;0;0
Node;AmplifyShaderEditor.CommentaryNode;141;-5112.286,-4298.721;Inherit;False;1084.798;396.9282;Comment;4;139;135;137;142;Edge Alpha;1,1,1,1;0;0
Node;AmplifyShaderEditor.GetLocalVarNode;120;-714.8984,-490.7244;Inherit;False;111;refraction;1;0;OBJECT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.GetLocalVarNode;121;-711.5148,-352.3047;Inherit;False;118;Depth;1;0;OBJECT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;43;-718.9389,-692.3254;Inherit;False;42;Albedo;1;0;OBJECT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.ClampOpNode;135;-4478.285,-4160.822;Inherit;False;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;134;-323.4842,537.5657;Inherit;False;137;EdgeAlpha;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.Vector3Node;19;-3394.07,-564.5625;Float;False;Constant;_WaveUp;Wave Up;2;0;Create;True;0;0;0;False;0;False;0,1,0;0,0,0;0;4;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3
Node;AmplifyShaderEditor.GetLocalVarNode;51;-499.1134,95.50463;Inherit;False;50;Edge;1;0;OBJECT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;137;-4251.488,-4165.506;Inherit;False;EdgeAlpha;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;73;-589.6431,-99.55717;Inherit;False;71;Normals;1;0;OBJECT;0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.RangedFloatNode;29;-3417.213,-255.7164;Float;False;Property;_WaveHeight;Wave Height;3;0;Create;True;0;0;0;False;0;False;1;0.0001;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;126;-2007.592,421.9574;Float;False;Constant;_Float2;Float 2;17;0;Create;True;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;30;-2809.657,-271.6122;Inherit;False;2;2;0;FLOAT3;0,0,0;False;1;FLOAT;0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.DistanceBasedTessNode;178;-1610.994,365.2245;Inherit;False;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.GetLocalVarNode;32;-313.4364,420.8902;Inherit;False;31;WaveHeight;1;0;OBJECT;0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.SamplerNode;176;17.11005,847.8187;Inherit;True;Property;_Alpha_texture;Alpha_texture;27;0;Create;True;0;0;0;False;0;False;-1;None;b92fff7590604d545a37e4906e60ed6d;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;20;-3097.592,-435.5868;Inherit;False;2;2;0;FLOAT3;0,0,0;False;1;FLOAT;0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;31;-2541.541,-272.8209;Float;False;WaveHeight;-1;True;1;0;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.RangedFloatNode;18;-2073.667,156.3414;Float;False;Constant;_Tesselation;Tesselation;2;0;Create;True;0;0;0;False;0;False;8;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;174;-195.7827,1514.942;Inherit;True;2;2;0;FLOAT3;0,0,0;False;1;FLOAT4;0,0,0,0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.LerpOp;119;-347.068,-532.5165;Inherit;False;3;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;2;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.DepthFade;142;-4819.691,-4142.556;Inherit;False;True;False;True;2;1;FLOAT3;0,0,0;False;0;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;127;-1993.551,660.3377;Float;False;Constant;_Float4;Float 4;17;0;Create;True;0;0;0;False;0;False;80;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;128;-1268.708,356.9485;Float;False;Tesselation;-1;True;1;0;FLOAT4;0,0,0,0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.RangedFloatNode;139;-5091.286,-4181.721;Inherit;False;Property;_EdgeAlphaDistance;Edge Alpha Distance;16;0;Create;True;0;0;0;False;0;False;0;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;130;-1809.843,102.0455;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;175;-410.4503,294.8318;Inherit;False;Property;_Metallic;Metallic;26;0;Create;True;0;0;0;False;0;False;0;0.8;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.StickyNoteNode;143;237.183,-273.0845;Inherit;False;554;640;New Note;;1,1,1,1;2023-08-02 $셰이더 경로 및 엣지 fade 값 수정$$이 셰이더를 정확히 쓰려면,$$해당 연출 씬에서 사용하는 카메라에$EnableDepthBuffer 스크립트를 반드시 넣을것$$aos 또는 openGL ES 3.0 버젼으로 $https://chulin28ho.tistory.com/661$을 위한 셰이더로 기존 Ocean_Water 셰이더랑 다르게$셰이더 모델 3.0으로 내렸음$그렇게 하기 위해선$$Output Node $$Tessellation 체크 off 해야함$;0;0
Node;AmplifyShaderEditor.RangedFloatNode;35;-413.7169,204.0339;Float;False;Property;_Smoothness;Smoothness;25;0;Create;True;0;0;0;False;0;False;0;0.497;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.StandardSurfaceOutputNode;0;333.3012,301.1234;Float;False;True;-1;2;ASEMaterialInspector;0;0;Standard;_TA_shader/Ocean_Water_Ripple;False;False;False;False;False;False;False;False;False;False;False;False;False;False;True;False;False;False;False;False;False;Off;0;False;;0;False;;False;0;False;;0;False;;False;0;Transparent;0.5;True;False;0;False;Transparent;;Transparent;All;9;d3d11;glcore;gles;gles3;metal;vulkan;xboxone;ps4;ps5;True;True;True;True;0;False;;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;False;2;15;10;25;False;0.5;False;2;5;False;;10;False;;0;0;False;;0;False;;0;False;;0;False;;0;False;0;0,0,0,0;VertexOffset;True;False;Cylindrical;False;True;Relative;0;;-1;-1;-1;-1;0;False;0;0;False;;-1;0;False;;0;0;0;False;0.1;False;;0;False;;False;16;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;2;FLOAT3;0,0,0;False;3;FLOAT;0;False;4;FLOAT;0;False;5;FLOAT;0;False;6;FLOAT3;0,0,0;False;7;FLOAT3;0,0,0;False;8;FLOAT;0;False;9;FLOAT;0;False;10;FLOAT;0;False;13;FLOAT3;0,0,0;False;11;FLOAT3;0,0,0;False;12;FLOAT3;0,0,0;False;14;FLOAT4;0,0,0,0;False;15;FLOAT3;0,0,0;False;0
WireConnection;10;0;9;1
WireConnection;10;1;9;3
WireConnection;11;0;10;0
WireConnection;14;0;13;0
WireConnection;14;1;15;0
WireConnection;59;0;58;0
WireConnection;16;0;14;0
WireConnection;16;1;17;0
WireConnection;74;0;56;0
WireConnection;74;1;75;0
WireConnection;67;0;66;0
WireConnection;68;0;64;0
WireConnection;68;1;67;0
WireConnection;21;0;16;0
WireConnection;60;0;74;0
WireConnection;60;1;59;0
WireConnection;57;0;74;0
WireConnection;57;1;58;0
WireConnection;65;0;63;0
WireConnection;65;1;66;0
WireConnection;146;0;144;0
WireConnection;146;1;145;0
WireConnection;61;0;57;0
WireConnection;61;2;65;0
WireConnection;87;0;86;0
WireConnection;87;1;89;0
WireConnection;62;0;60;0
WireConnection;62;2;68;0
WireConnection;96;0;86;0
WireConnection;96;1;97;0
WireConnection;95;0;96;0
WireConnection;7;0;6;0
WireConnection;7;1;8;0
WireConnection;25;0;27;0
WireConnection;36;0;54;0
WireConnection;36;1;61;0
WireConnection;36;5;70;0
WireConnection;55;0;54;0
WireConnection;55;1;62;0
WireConnection;55;5;70;0
WireConnection;90;0;87;0
WireConnection;90;1;88;0
WireConnection;148;0;146;0
WireConnection;148;1;147;0
WireConnection;3;0;22;0
WireConnection;3;2;5;0
WireConnection;3;1;7;0
WireConnection;94;0;95;0
WireConnection;85;0;76;0
WireConnection;85;1;90;0
WireConnection;69;0;36;0
WireConnection;69;1;55;0
WireConnection;23;0;25;0
WireConnection;23;2;5;0
WireConnection;23;1;7;0
WireConnection;149;0;148;0
WireConnection;100;0;85;1
WireConnection;100;1;94;0
WireConnection;24;0;23;0
WireConnection;154;0;149;0
WireConnection;1;0;3;0
WireConnection;71;0;69;0
WireConnection;157;0;153;0
WireConnection;101;0;100;0
WireConnection;81;0;78;0
WireConnection;81;1;82;0
WireConnection;26;0;1;0
WireConnection;26;1;24;0
WireConnection;155;0;152;0
WireConnection;28;0;26;0
WireConnection;79;0;81;0
WireConnection;79;1;80;0
WireConnection;91;0;101;0
WireConnection;161;0;155;0
WireConnection;161;1;158;2
WireConnection;45;0;46;0
WireConnection;159;0;157;0
WireConnection;159;1;156;0
WireConnection;106;0;105;0
WireConnection;106;1;107;0
WireConnection;104;0;103;0
WireConnection;77;0;76;0
WireConnection;77;1;79;0
WireConnection;115;0;116;0
WireConnection;164;0;159;0
WireConnection;164;1;161;0
WireConnection;108;0;104;0
WireConnection;108;1;106;0
WireConnection;47;0;45;0
WireConnection;167;0;164;0
WireConnection;168;0;163;0
WireConnection;168;1;162;0
WireConnection;109;0;108;0
WireConnection;123;0;115;0
WireConnection;83;0;47;0
WireConnection;83;1;77;0
WireConnection;92;0;38;0
WireConnection;92;1;93;0
WireConnection;41;0;40;0
WireConnection;117;0;123;0
WireConnection;110;0;109;0
WireConnection;169;0;165;0
WireConnection;169;1;163;0
WireConnection;169;2;168;0
WireConnection;39;0;37;0
WireConnection;39;1;92;0
WireConnection;39;2;41;0
WireConnection;48;0;83;0
WireConnection;48;1;49;0
WireConnection;170;0;166;0
WireConnection;170;1;167;0
WireConnection;172;0;169;0
WireConnection;172;1;170;0
WireConnection;118;0;117;0
WireConnection;52;0;48;0
WireConnection;111;0;110;0
WireConnection;42;0;39;0
WireConnection;50;0;52;0
WireConnection;173;0;172;0
WireConnection;173;1;171;0
WireConnection;135;0;142;0
WireConnection;137;0;135;0
WireConnection;30;0;20;0
WireConnection;30;1;26;0
WireConnection;178;0;130;0
WireConnection;178;1;126;0
WireConnection;178;2;127;0
WireConnection;176;1;177;0
WireConnection;20;0;19;0
WireConnection;20;1;29;0
WireConnection;31;0;30;0
WireConnection;174;0;173;0
WireConnection;174;1;147;0
WireConnection;119;0;43;0
WireConnection;119;1;120;0
WireConnection;119;2;121;0
WireConnection;142;0;139;0
WireConnection;128;0;178;0
WireConnection;130;0;29;0
WireConnection;130;1;18;0
WireConnection;0;0;119;0
WireConnection;0;1;73;0
WireConnection;0;2;51;0
WireConnection;0;3;175;0
WireConnection;0;4;35;0
WireConnection;0;9;176;0
WireConnection;0;11;174;0
ASEEND*/
//CHKSM=924EE5FF4C23492189370ACDA2DD7F24291421FE
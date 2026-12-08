// Made with Amplify Shader Editor v1.9.1.5
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "etoylab_effect/fresnel_glitch"
{
	Properties
	{
		[Toggle(_CUSTOMVERTEX_ON_ON)] _customvertex_on("커스텀버택스 스트림 사용", Float) = 0
		[HDR]_fresnelcolor1("fresnel color", Color) = (1,1,1,1)
		_fresnelScale1("fresnel Scale", Float) = 2
		_fresnelPower1("fresnel Power", Float) = 5
		_Dissolve_value("Dissolve_value", Range( 0 , 1)) = 0
		_Smoothness_value("Smoothness_value", Range( 0 , 1)) = 0
		_MaskTex("MaskTex", 2D) = "white" {}
		[Header(______________________________________________________________________________________________)][Header(___vertex_noise_tiling___)][Space(10) ]_Tiling_x_y("Tiling_x_y", Vector) = (5,5,0,0)
		_noise_val("noise_val", Float) = 1
		[Header(______________________________________________________________________________________________)][Header(_Object_X_vertex_move_Val__)][Header(__X_move_min___ Y_move_max___Z_Giltch_Time_val___W_Not_used__)][Header(______________________________________________________________________________________________)][Space(10) ]_Glitch_X_val("Vertex X position val", Vector) = (-1,1,1,0)
		[Header(_______________________________________________)][Header(_Object_Y_vertex_move_Val__)][Header(__X_move_min___ Y_move_max___Z_Giltch_Time_val___W_Not_used__)][Header(______________________________________________________________________________________________)][Space(10) ]_Glitch_Y_val("Vertex Y position val", Vector) = (-1,1,1,0)
		[Header(______________________________________________________________________________________________)][Header(_Object_Z_vertex_move_Val__)][Header(__X_move_min___ Y_move_max___Z_Giltch_Time_val___W_Not_used__)][Header(______________________________________________________________________________________________)][Space(10) ]_Glitch_Z_val("Vertex Z position val", Vector) = (-1,1,1,0)

	}
	
	SubShader
	{
		
		
		Tags { "RenderType"="Opaque" }
	LOD 100

		CGINCLUDE
		#pragma target 3.0
		ENDCG
		Blend One One
		BlendOp Add, Add
		AlphaToMask Off
		Cull Off
		ColorMask RGBA
		ZWrite Off
		ZTest LEqual
		Offset 0 , 0
		
		
		
		Pass
		{
			Name "Unlit"

			CGPROGRAM

			

			#ifndef UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX
			//only defining to not throw compilation error over Unity 5.5
			#define UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input)
			#endif
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "UnityCG.cginc"
			#include "UnityShaderVariables.cginc"
			#define ASE_NEEDS_FRAG_WORLD_POSITION
			#pragma multi_compile_local __ _CUSTOMVERTEX_ON_ON


			struct appdata
			{
				float4 vertex : POSITION;
				float4 color : COLOR;
				float4 ase_texcoord : TEXCOORD0;
				float3 ase_normal : NORMAL;
				float4 ase_texcoord1 : TEXCOORD1;
				float4 ase_texcoord2 : TEXCOORD2;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};
			
			struct v2f
			{
				float4 vertex : SV_POSITION;
				#ifdef ASE_NEEDS_FRAG_WORLD_POSITION
				float3 worldPos : TEXCOORD0;
				#endif
				float4 ase_color : COLOR;
				float4 ase_texcoord1 : TEXCOORD1;
				float4 ase_texcoord2 : TEXCOORD2;
				float4 ase_texcoord3 : TEXCOORD3;
				float4 ase_texcoord4 : TEXCOORD4;
				UNITY_VERTEX_INPUT_INSTANCE_ID
				UNITY_VERTEX_OUTPUT_STEREO
			};

			uniform float3 _Glitch_X_val;
			uniform float _noise_val;
			uniform float2 _Tiling_x_y;
			uniform float3 _Glitch_Y_val;
			uniform float3 _Glitch_Z_val;
			uniform float _fresnelScale1;
			uniform float _fresnelPower1;
			uniform float4 _fresnelcolor1;
			uniform float _Dissolve_value;
			uniform float _Smoothness_value;
			uniform sampler2D _MaskTex;
					float2 voronoihash77( float2 p )
					{
						
						p = float2( dot( p, float2( 127.1, 311.7 ) ), dot( p, float2( 269.5, 183.3 ) ) );
						return frac( sin( p ) *43758.5453);
					}
			
					float voronoi77( float2 v, float time, inout float2 id, inout float2 mr, float smoothness, inout float2 smoothId )
					{
						float2 n = floor( v );
						float2 f = frac( v );
						float F1 = 8.0;
						float F2 = 8.0; float2 mg = 0;
						for ( int j = -1; j <= 1; j++ )
						{
							for ( int i = -1; i <= 1; i++ )
						 	{
						 		float2 g = float2( i, j );
						 		float2 o = voronoihash77( n + g );
								o = ( sin( time + o * 6.2831 ) * 0.5 + 0.5 ); float2 r = f - g - o;
								float d = 0.5 * dot( r, r );
						 		if( d<F1 ) {
						 			F2 = F1;
						 			F1 = d; mg = g; mr = r; id = o;
						 		} else if( d<F2 ) {
						 			F2 = d;
						
						 		}
						 	}
						}
						return F1;
					}
			

			
			v2f vert ( appdata v )
			{
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				UNITY_TRANSFER_INSTANCE_ID(v, o);

				float3 temp_output_161_0 = float3( 0,0,0 );
				float2 temp_cast_0 = (( _Time.y * _Glitch_X_val.z )).xx;
				float dotResult4_g5 = dot( temp_cast_0 , float2( 12.9898,78.233 ) );
				float lerpResult10_g5 = lerp( _Glitch_X_val.x , _Glitch_X_val.y , frac( ( sin( dotResult4_g5 ) * 43758.55 ) ));
				float time77 = 0.0;
				float2 voronoiSmoothId77 = 0;
				float2 texCoord81 = v.ase_texcoord.xy * _Tiling_x_y + float2( 0,0 );
				float2 coords77 = texCoord81 * _noise_val;
				float2 id77 = 0;
				float2 uv77 = 0;
				float voroi77 = voronoi77( coords77, time77, id77, uv77, 0, voronoiSmoothId77 );
				float mulTime68 = _Time.y * 0.5;
				float2 temp_cast_1 = (mulTime68).xx;
				float dotResult4_g9 = dot( temp_cast_1 , float2( 12.9898,78.233 ) );
				float lerpResult10_g9 = lerp( 0.0 , 1.0 , frac( ( sin( dotResult4_g9 ) * 43758.55 ) ));
				float2 temp_cast_2 = (( _Time.y * _Glitch_Y_val.z )).xx;
				float dotResult4_g4 = dot( temp_cast_2 , float2( 12.9898,78.233 ) );
				float lerpResult10_g4 = lerp( _Glitch_Y_val.x , _Glitch_Y_val.y , frac( ( sin( dotResult4_g4 ) * 43758.55 ) ));
				float2 temp_cast_3 = (mulTime68).xx;
				float dotResult4_g8 = dot( temp_cast_3 , float2( 12.9898,78.233 ) );
				float lerpResult10_g8 = lerp( 0.0 , 1.0 , frac( ( sin( dotResult4_g8 ) * 43758.55 ) ));
				float2 temp_cast_4 = (( _Time.y * _Glitch_Z_val.z )).xx;
				float dotResult4_g10 = dot( temp_cast_4 , float2( 12.9898,78.233 ) );
				float lerpResult10_g10 = lerp( _Glitch_Z_val.x , _Glitch_Z_val.y , frac( ( sin( dotResult4_g10 ) * 43758.55 ) ));
				float2 temp_cast_5 = (mulTime68).xx;
				float dotResult4_g7 = dot( temp_cast_5 , float2( 12.9898,78.233 ) );
				float lerpResult10_g7 = lerp( 0.0 , 1.0 , frac( ( sin( dotResult4_g7 ) * 43758.55 ) ));
				float3 appendResult7 = (float3(( temp_output_161_0.x + ( ( lerpResult10_g5 * voroi77 * v.ase_normal.x ) * step( (0.0 + (( _SinTime.w * _Glitch_X_val.z ) - 0.0) * (1.0 - 0.0) / (1.0 - 0.0)) , lerpResult10_g9 ) ) ) , ( temp_output_161_0.y + ( ( lerpResult10_g4 * voroi77 * v.ase_normal.y ) * step( (0.0 + (( _SinTime.w * _Glitch_Y_val.z ) - -1.0) * (1.0 - 0.0) / (1.0 - -1.0)) , lerpResult10_g8 ) ) ) , ( temp_output_161_0.z + ( ( lerpResult10_g10 * voroi77 * v.ase_normal.z ) * step( (0.0 + (( _SinTime.w * _Glitch_Z_val.z ) - -1.0) * (1.0 - 0.0) / (1.0 - -1.0)) , lerpResult10_g7 ) ) )));
				float3 vertex_glitch39 = appendResult7;
				
				float3 ase_worldNormal = UnityObjectToWorldNormal(v.ase_normal);
				o.ase_texcoord1.xyz = ase_worldNormal;
				
				o.ase_color = v.color;
				o.ase_texcoord2 = v.ase_texcoord1;
				o.ase_texcoord3 = v.ase_texcoord2;
				o.ase_texcoord4.xy = v.ase_texcoord.xy;
				
				//setting value to unused interpolator channels and avoid initialization warnings
				o.ase_texcoord1.w = 0;
				o.ase_texcoord4.zw = 0;
				float3 vertexValue = float3(0, 0, 0);
				#if ASE_ABSOLUTE_VERTEX_POS
				vertexValue = v.vertex.xyz;
				#endif
				vertexValue = vertex_glitch39;
				#if ASE_ABSOLUTE_VERTEX_POS
				v.vertex.xyz = vertexValue;
				#else
				v.vertex.xyz += vertexValue;
				#endif
				o.vertex = UnityObjectToClipPos(v.vertex);

				#ifdef ASE_NEEDS_FRAG_WORLD_POSITION
				o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
				#endif
				return o;
			}
			
			fixed4 frag (v2f i ) : SV_Target
			{
				UNITY_SETUP_INSTANCE_ID(i);
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				fixed4 finalColor;
				#ifdef ASE_NEEDS_FRAG_WORLD_POSITION
				float3 WorldPosition = i.worldPos;
				#endif
				float3 ase_worldViewDir = UnityWorldSpaceViewDir(WorldPosition);
				ase_worldViewDir = normalize(ase_worldViewDir);
				float3 ase_worldNormal = i.ase_texcoord1.xyz;
				#ifdef _CUSTOMVERTEX_ON_ON
				float staticSwitch146 = i.ase_texcoord2.x;
				#else
				float staticSwitch146 = _fresnelScale1;
				#endif
				#ifdef _CUSTOMVERTEX_ON_ON
				float staticSwitch145 = i.ase_texcoord2.y;
				#else
				float staticSwitch145 = _fresnelPower1;
				#endif
				float fresnelNdotV143 = dot( ase_worldNormal, ase_worldViewDir );
				float fresnelNode143 = ( 0.0 + staticSwitch146 * pow( 1.0 - fresnelNdotV143, staticSwitch145 ) );
				#ifdef _CUSTOMVERTEX_ON_ON
				float4 staticSwitch144 = i.ase_texcoord3;
				#else
				float4 staticSwitch144 = _fresnelcolor1;
				#endif
				float4 appendResult141 = (float4(0.0 , 0.0 , _Dissolve_value , _Smoothness_value));
				float4 break134 = i.ase_texcoord2;
				float4 appendResult133 = (float4(1.0 , 1.0 , break134.z , break134.w));
				float4 disoolve_softness135 = appendResult133;
				#ifdef _CUSTOMVERTEX_ON_ON
				float4 staticSwitch140 = disoolve_softness135;
				#else
				float4 staticSwitch140 = appendResult141;
				#endif
				float4 break122 = staticSwitch140;
				float temp_output_136_0 = (( 0.0 - break122.w ) + (break122.z - 0.0) * (1.0 - ( 0.0 - break122.w )) / (1.0 - 0.0));
				float2 texCoord148 = i.ase_texcoord4.xy * float2( 1,1 ) + float2( 0,0 );
				float smoothstepResult131 = smoothstep( temp_output_136_0 , ( temp_output_136_0 + break122.w ) , ( 1.0 - tex2D( _MaskTex, texCoord148 ).r ));
				
				
				finalColor = ( ( i.ase_color * ( fresnelNode143 * staticSwitch144 ) ) * smoothstepResult131 );
				return finalColor;
			}
			ENDCG
		}
	}
	CustomEditor "ASEMaterialInspector"
	
	Fallback Off
}
/*ASEBEGIN
Version=19105
Node;AmplifyShaderEditor.CommentaryNode;151;-2380.076,-3329.686;Inherit;False;2164.92;1318.948;Comment;14;120;121;122;127;128;131;136;137;140;141;142;147;148;149;;1,1,1,1;0;0
Node;AmplifyShaderEditor.CommentaryNode;61;-2104.046,104.1532;Inherit;False;2848.013;1675.668;Comment;43;3;20;23;7;39;2;12;24;31;28;25;13;37;38;6;43;46;34;47;57;55;58;59;62;63;64;65;67;66;68;69;71;70;72;73;74;76;77;80;81;160;161;162;;1,1,1,1;0;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;24;-541.5692,928.9716;Inherit;True;3;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;31;-543.9772,1201.458;Inherit;True;3;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.FunctionNode;25;-905.5432,918.7026;Inherit;True;Random Range;-1;;4;7b754edb8aebbfb4a9ace907af661cfc;0;3;1;FLOAT2;0,0;False;2;FLOAT;-2;False;3;FLOAT;2;False;1;FLOAT;0
Node;AmplifyShaderEditor.FunctionNode;13;-911.5632,645.6661;Inherit;True;Random Range;-1;;5;7b754edb8aebbfb4a9ace907af661cfc;0;3;1;FLOAT2;0,0;False;2;FLOAT;-2;False;3;FLOAT;2;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;37;-1073.336,823.3447;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;38;-1061.031,1119.67;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;34;-1085.383,421.5195;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;58;-1889.304,839.3057;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;59;-1885.404,1136.156;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;57;-1899.852,530.2855;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.TFHCRemapNode;64;-1717.811,1150.362;Inherit;False;5;0;FLOAT;0;False;1;FLOAT;-1;False;2;FLOAT;1;False;3;FLOAT;0;False;4;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.TFHCRemapNode;62;-1741.212,493.8619;Inherit;False;5;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;3;FLOAT;0;False;4;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.TFHCRemapNode;63;-1730.812,850.0618;Inherit;False;5;0;FLOAT;0;False;1;FLOAT;-1;False;2;FLOAT;1;False;3;FLOAT;0;False;4;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.TimeNode;6;-1594.346,160.6532;Inherit;True;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.Vector3Node;43;-1466.8,590.5474;Inherit;False;Property;_Glitch_X_val;Vertex X position val;9;1;[Header];Create;False;4;______________________________________________________________________________________________;_Object_X_vertex_move_Val__;__X_move_min___ Y_move_max___Z_Giltch_Time_val___W_Not_used__;______________________________________________________________________________________________;0;0;False;1;Space(10) ;False;-1,1,1;-1.2,1.2,1;0;4;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3
Node;AmplifyShaderEditor.Vector3Node;46;-1451.635,966.8827;Inherit;False;Property;_Glitch_Y_val;Vertex Y position val;10;1;[Header];Create;False;4;_______________________________________________;_Object_Y_vertex_move_Val__;__X_move_min___ Y_move_max___Z_Giltch_Time_val___W_Not_used__;______________________________________________________________________________________________;0;0;False;1;Space(10) ;False;-1,1,1;-0.05,0.05,1;0;4;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3
Node;AmplifyShaderEditor.StepOpNode;71;-1472.112,1467.562;Inherit;False;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.FunctionNode;66;-1747.714,1350.562;Inherit;False;Random Range;-1;;7;7b754edb8aebbfb4a9ace907af661cfc;0;3;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.StepOpNode;70;-1476.011,1130.862;Inherit;False;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.FunctionNode;67;-1728.213,1019.062;Inherit;False;Random Range;-1;;8;7b754edb8aebbfb4a9ace907af661cfc;0;3;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.StepOpNode;69;-1473.411,759.0607;Inherit;False;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;39;519.9682,307.4203;Inherit;True;vertex_glitch;-1;True;1;0;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.DynamicAppendNode;7;424.5286,824.1217;Inherit;True;FLOAT3;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.SimpleAddOpNode;23;153.2766,1122.151;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SinTimeNode;55;-2066.847,730.2717;Inherit;False;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.FunctionNode;65;-1724.31,690.1616;Inherit;False;Random Range;-1;;9;7b754edb8aebbfb4a9ace907af661cfc;0;3;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleTimeNode;68;-2077.411,981.9607;Inherit;False;1;0;FLOAT;0.5;False;1;FLOAT;0
Node;AmplifyShaderEditor.VoronoiNode;77;-727.338,1470.162;Inherit;True;0;0;1;0;1;False;1;False;False;False;4;0;FLOAT2;0,0;False;1;FLOAT;0;False;2;FLOAT;1;False;3;FLOAT;0;False;3;FLOAT;0;FLOAT2;1;FLOAT2;2
Node;AmplifyShaderEditor.RangedFloatNode;76;-931.2373,1695.962;Inherit;False;Property;_noise_val;noise_val;8;0;Create;True;0;0;0;False;0;False;1;2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode;3;179.3219,602.8503;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;72;-216.8903,633.6804;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;73;-202.2893,927.4806;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;12;-518.1833,640.84;Inherit;True;3;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.TextureCoordinatesNode;81;-1069.682,1496.576;Inherit;False;0;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.FunctionNode;28;-892.5762,1183.745;Inherit;True;Random Range;-1;;10;7b754edb8aebbfb4a9ace907af661cfc;0;3;1;FLOAT2;0,0;False;2;FLOAT;-2;False;3;FLOAT;2;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;74;-201.0903,1186.581;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;118;-3584.69,-1847.819;Inherit;False;1242.94;727.3485;UV CH1;4;139;135;134;133;//fresnel scale,fresnel power //dissolve softness value;1,1,1,1;0;0
Node;AmplifyShaderEditor.CommentaryNode;119;-1748.039,-861.945;Inherit;False;320;275;UV CH3_color;1;138;;1,1,1,1;0;0
Node;AmplifyShaderEditor.RangedFloatNode;123;-2046.862,-1458.7;Inherit;False;Property;_fresnelPower1;fresnel Power;3;0;Create;True;0;0;0;False;0;False;5;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;124;-2045.214,-1755.373;Inherit;False;Property;_fresnelScale1;fresnel Scale;2;0;Create;True;0;0;0;False;0;False;2;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.ColorNode;125;-1682.883,-1045.672;Inherit;False;Property;_fresnelcolor1;fresnel color;1;1;[HDR];Create;True;0;0;0;False;0;False;1,1,1,1;1,1,1,1;True;0;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.VertexColorNode;126;-754.6418,-1498.326;Inherit;True;0;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;129;-823.499,-1221.635;Inherit;True;2;2;0;FLOAT;0;False;1;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;130;-365.6837,-1326.262;Inherit;True;2;2;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;132;36.82524,-1916.787;Inherit;True;2;2;0;COLOR;0,0,0,0;False;1;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.DynamicAppendNode;133;-2804.506,-1742.709;Inherit;False;FLOAT4;4;0;FLOAT;1;False;1;FLOAT;1;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.BreakToComponentsNode;134;-3066.236,-1743.023;Inherit;True;FLOAT4;1;0;FLOAT4;0,0,0,0;False;16;FLOAT;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT;5;FLOAT;6;FLOAT;7;FLOAT;8;FLOAT;9;FLOAT;10;FLOAT;11;FLOAT;12;FLOAT;13;FLOAT;14;FLOAT;15
Node;AmplifyShaderEditor.RegisterLocalVarNode;135;-2616.187,-1761.029;Inherit;True;disoolve_softness;-1;True;1;0;FLOAT4;0,0,0,0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.TexCoordVertexDataNode;138;-1710.04,-806.1448;Inherit;True;2;4;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.TexCoordVertexDataNode;139;-3537.031,-1604.49;Inherit;True;1;4;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.FresnelNode;143;-1300.819,-1415.963;Inherit;True;Standard;WorldNormal;ViewDir;False;False;5;0;FLOAT3;0,0,1;False;4;FLOAT3;0,0,0;False;1;FLOAT;0;False;2;FLOAT;1;False;3;FLOAT;5;False;1;FLOAT;0
Node;AmplifyShaderEditor.StaticSwitch;146;-1665.954,-1567.122;Inherit;True;Property;_customvertex_on2;커스텀버택스 스트림 사용;0;0;Create;False;0;0;0;False;0;False;1;0;0;True;;Toggle;2;Key0;Key1;Reference;144;True;True;All;9;1;FLOAT;0;False;0;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;4;FLOAT;0;False;5;FLOAT;0;False;6;FLOAT;0;False;7;FLOAT;0;False;8;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.StaticSwitch;145;-1684.445,-1309.421;Inherit;True;Property;_customvertex_on3;커스텀버택스 스트림 사용;0;0;Create;False;0;0;0;False;0;False;1;0;0;True;;Toggle;2;Key0;Key1;Reference;144;True;True;All;9;1;FLOAT;0;False;0;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;4;FLOAT;0;False;5;FLOAT;0;False;6;FLOAT;0;False;7;FLOAT;0;False;8;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.StaticSwitch;144;-1289.419,-1039.772;Inherit;True;Property;_customvertex_on;커스텀버택스 스트림 사용;0;0;Create;False;0;0;0;False;0;False;1;0;0;True;;Toggle;2;Key0;Key1;Create;True;True;All;9;1;COLOR;0,0,0,0;False;0;COLOR;0,0,0,0;False;2;COLOR;0,0,0,0;False;3;COLOR;0,0,0,0;False;4;COLOR;0,0,0,0;False;5;COLOR;0,0,0,0;False;6;COLOR;0,0,0,0;False;7;COLOR;0,0,0,0;False;8;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.TemplateMultiPassMasterNode;150;1159.368,-755.9596;Float;False;True;-1;2;ASEMaterialInspector;100;5;etoylab_effect/fresnel_glitch;0770190933193b94aaa3065e307002fa;True;Unlit;0;0;Unlit;2;True;True;4;1;False;;1;False;;0;5;False;;10;False;;True;0;False;;1;False;;False;False;False;False;False;False;False;False;False;True;0;False;;True;True;2;False;;False;True;True;True;True;True;0;False;;False;False;False;False;False;False;False;True;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;True;True;2;False;;True;3;False;;True;True;0;False;;0;False;;True;1;RenderType=Opaque=RenderType;True;2;False;0;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;0;;0;0;Standard;1;Vertex Position,InvertActionOnDeselection;1;0;0;1;True;False;;False;0
Node;AmplifyShaderEditor.Vector3Node;47;-1446.721,1273.483;Inherit;False;Property;_Glitch_Z_val;Vertex Z position val;11;1;[Header];Create;False;4;______________________________________________________________________________________________;_Object_Z_vertex_move_Val__;__X_move_min___ Y_move_max___Z_Giltch_Time_val___W_Not_used__;______________________________________________________________________________________________;0;0;False;1;Space(10) ;False;-1,1,1;-0.2,0.2,1;0;4;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3
Node;AmplifyShaderEditor.Vector2Node;80;-1300.637,1494.762;Inherit;False;Property;_Tiling_x_y;Tiling_x_y;7;1;[Header];Create;True;2;______________________________________________________________________________________________;___vertex_noise_tiling___;0;0;False;1;Space(10) ;False;5,5;8,8;0;3;FLOAT2;0;FLOAT;1;FLOAT;2
Node;AmplifyShaderEditor.RangedFloatNode;120;-2330.076,-2762.698;Inherit;False;Property;_Dissolve_value;Dissolve_value;4;0;Create;True;0;0;0;False;0;False;0;0;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;121;-2321.28,-2514.901;Inherit;False;Property;_Smoothness_value;Smoothness_value;5;0;Create;True;0;0;0;False;0;False;0;1;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.BreakToComponentsNode;122;-1437.451,-2572.041;Inherit;True;FLOAT4;1;0;FLOAT4;0,0,0,0;False;16;FLOAT;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT;5;FLOAT;6;FLOAT;7;FLOAT;8;FLOAT;9;FLOAT;10;FLOAT;11;FLOAT;12;FLOAT;13;FLOAT;14;FLOAT;15
Node;AmplifyShaderEditor.SimpleAddOpNode;127;-700.0526,-2334.719;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.OneMinusNode;128;-668.4567,-3071.686;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SmoothstepOpNode;131;-469.156,-2548.441;Inherit;True;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.TFHCRemapNode;136;-890.343,-2576.804;Inherit;False;5;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;3;FLOAT;0;False;4;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleSubtractOpNode;137;-1183.651,-2347.94;Inherit;True;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.DynamicAppendNode;141;-2002.279,-2670.901;Inherit;True;FLOAT4;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.GetLocalVarNode;142;-2136.289,-2240.738;Inherit;True;135;disoolve_softness;1;0;OBJECT;;False;1;FLOAT4;0
Node;AmplifyShaderEditor.TexturePropertyNode;147;-1500.457,-3279.686;Inherit;True;Property;_MaskTex;MaskTex;6;0;Create;True;0;0;0;False;0;False;None;e976bb7826e474d46880a9026172464e;False;white;Auto;Texture2D;-1;0;2;SAMPLER2D;0;SAMPLERSTATE;1
Node;AmplifyShaderEditor.TextureCoordinatesNode;148;-1516.457,-3071.686;Inherit;True;0;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SamplerNode;149;-1068.457,-3087.686;Inherit;True;Property;_TextureSample1;Texture Sample 1;1;0;Create;True;0;0;0;False;0;False;-1;None;None;True;0;False;white;Auto;False;Instance;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.StickyNoteNode;154;815.5773,-1556.246;Inherit;False;717.9556;670.9927;New Note;;1,1,1,1;서포터 스킬 154번 투사체용$$$;0;0
Node;AmplifyShaderEditor.StaticSwitch;140;-1718.083,-2587.905;Inherit;True;Property;_Keyword0;Keyword 0;0;0;Create;True;0;0;0;False;0;False;0;0;0;True;;Toggle;2;Key0;Key1;Reference;144;True;True;All;9;1;FLOAT4;0,0,0,0;False;0;FLOAT4;0,0,0,0;False;2;FLOAT4;0,0,0,0;False;3;FLOAT4;0,0,0,0;False;4;FLOAT4;0,0,0,0;False;5;FLOAT4;0,0,0,0;False;6;FLOAT4;0,0,0,0;False;7;FLOAT4;0,0,0,0;False;8;FLOAT4;0,0,0,0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.NormalVertexDataNode;2;-855.5112,301.0332;Inherit;True;0;5;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SimpleAddOpNode;20;176.8678,867.9467;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.PosFromTransformMatrix;160;-498.2272,299.775;Inherit;False;1;0;FLOAT4x4;1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1;False;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.PosVertexDataNode;162;-301.2272,317.775;Inherit;False;0;0;5;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.TransformPositionNode;161;-110.2272,320.775;Inherit;True;Object;Object;False;Fast;True;1;0;FLOAT3;0,0,0;False;4;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3
Node;AmplifyShaderEditor.GetLocalVarNode;41;457.1679,-685.698;Inherit;True;39;vertex_glitch;1;0;OBJECT;;False;1;FLOAT3;0
WireConnection;24;0;25;0
WireConnection;24;1;77;0
WireConnection;24;2;2;2
WireConnection;31;0;28;0
WireConnection;31;1;77;0
WireConnection;31;2;2;3
WireConnection;25;1;37;0
WireConnection;25;2;46;1
WireConnection;25;3;46;2
WireConnection;13;1;34;0
WireConnection;13;2;43;1
WireConnection;13;3;43;2
WireConnection;37;0;6;2
WireConnection;37;1;46;3
WireConnection;38;0;6;2
WireConnection;38;1;47;3
WireConnection;34;0;6;2
WireConnection;34;1;43;3
WireConnection;58;0;55;4
WireConnection;58;1;46;3
WireConnection;59;0;55;4
WireConnection;59;1;47;3
WireConnection;57;0;55;4
WireConnection;57;1;43;3
WireConnection;64;0;59;0
WireConnection;62;0;57;0
WireConnection;63;0;58;0
WireConnection;71;0;64;0
WireConnection;71;1;66;0
WireConnection;66;1;68;0
WireConnection;70;0;63;0
WireConnection;70;1;67;0
WireConnection;67;1;68;0
WireConnection;69;0;62;0
WireConnection;69;1;65;0
WireConnection;39;0;7;0
WireConnection;7;0;3;0
WireConnection;7;1;20;0
WireConnection;7;2;23;0
WireConnection;23;0;161;3
WireConnection;23;1;74;0
WireConnection;65;1;68;0
WireConnection;77;0;81;0
WireConnection;77;2;76;0
WireConnection;3;0;161;1
WireConnection;3;1;72;0
WireConnection;72;0;12;0
WireConnection;72;1;69;0
WireConnection;73;0;24;0
WireConnection;73;1;70;0
WireConnection;12;0;13;0
WireConnection;12;1;77;0
WireConnection;12;2;2;1
WireConnection;81;0;80;0
WireConnection;28;1;38;0
WireConnection;28;2;47;1
WireConnection;28;3;47;2
WireConnection;74;0;31;0
WireConnection;74;1;71;0
WireConnection;129;0;143;0
WireConnection;129;1;144;0
WireConnection;130;0;126;0
WireConnection;130;1;129;0
WireConnection;132;0;130;0
WireConnection;132;1;131;0
WireConnection;133;2;134;2
WireConnection;133;3;134;3
WireConnection;134;0;139;0
WireConnection;135;0;133;0
WireConnection;143;2;146;0
WireConnection;143;3;145;0
WireConnection;146;1;124;0
WireConnection;146;0;139;1
WireConnection;145;1;123;0
WireConnection;145;0;139;2
WireConnection;144;1;125;0
WireConnection;144;0;138;0
WireConnection;150;0;132;0
WireConnection;150;1;41;0
WireConnection;122;0;140;0
WireConnection;127;0;136;0
WireConnection;127;1;122;3
WireConnection;128;0;149;1
WireConnection;131;0;128;0
WireConnection;131;1;136;0
WireConnection;131;2;127;0
WireConnection;136;0;122;2
WireConnection;136;3;137;0
WireConnection;137;1;122;3
WireConnection;141;2;120;0
WireConnection;141;3;121;0
WireConnection;149;0;147;0
WireConnection;149;1;148;0
WireConnection;140;1;141;0
WireConnection;140;0;142;0
WireConnection;20;0;161;2
WireConnection;20;1;73;0
ASEEND*/
//CHKSM=6046F2ED40C6CD7BA5963986D505667A6C323C59
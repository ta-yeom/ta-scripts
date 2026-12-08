// Made with Amplify Shader Editor v1.9.9.5
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "_TA_shader/Test_hurricain"
{
	Properties
	{
		[HDR] _Front_Color( "Front_Color", Color ) = ( 1, 0.6823899, 0.6823899, 0 )
		[HDR] _Back_Color( "Back_Color", Color ) = ( 0.03212547, 0, 1, 0 )
		[NoScaleOffset] _MainTex( "MainTex", 2D ) = "white" {}
		_MainTex_Tiling_Offset( "MainTex_Tiling_Offset", Vector ) = ( 1, 1, 0, 0 )
		_Main_U_Speed( "Main_U_Speed", Float ) = 0
		_Main_V_Speed( "Main_V_Speed", Float ) = 0
		[NoScaleOffset] _MaskTex( "MaskTex", 2D ) = "white" {}
		_MaskTex_Tiling_Offset( "MaskTex_Tiling_Offset", Vector ) = ( 1, 1, 0, 0 )
		_Mask_U_Speed( "Mask_U_Speed", Float ) = 0
		_Mask_V_Speed( "Mask_V_Speed", Float ) = 0
		_Dissolve_value( "Dissolve_value", Range( 0, 1 ) ) = 0.7734768
		_Smoothness_value( "Smoothness_value", Range( 0, 1 ) ) = 1
		_range( "range", Range( 0, 1 ) ) = 0.5

	}
	
	SubShader
	{
		LOD 0

		Tags { "RenderType"="TransparentCutout" }
		
		Pass
		{
			
			Name "First"
			CGINCLUDE
			#pragma target 3.0
			ENDCG
			Blend Off
			AlphaToMask Off
			Cull Back
			ColorMask RGBA
			ZWrite On
			ZTest LEqual
			Offset 0 , 0
			
			CGPROGRAM
			#define ASE_VERSION 19905

			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			#include "UnityShaderVariables.cginc"
			#define ASE_NEEDS_TEXTURE_COORDINATES0
			#define ASE_NEEDS_FRAG_COLOR
			#define ASE_NEEDS_FRAG_TEXTURE_COORDINATES0


			struct appdata
			{
				float4 vertex : POSITION;
				UNITY_VERTEX_INPUT_INSTANCE_ID
				float4 ase_color : COLOR;
				float4 ase_texcoord : TEXCOORD0;
			};
			
			struct v2f
			{
				float4 vertex : SV_POSITION;
				UNITY_VERTEX_OUTPUT_STEREO
				float4 ase_color : COLOR;
				float4 ase_texcoord : TEXCOORD0;
			};

			uniform sampler2D _MainTex;
			uniform float4 _MainTex_Tiling_Offset;
			uniform float _Main_U_Speed;
			uniform float _Main_V_Speed;
			uniform float4 _Front_Color;
			uniform float _Dissolve_value;
			uniform float _Smoothness_value;
			uniform sampler2D _MaskTex;
			uniform float4 _MaskTex_Tiling_Offset;
			uniform float _Mask_U_Speed;
			uniform float _Mask_V_Speed;
			uniform float _range;

			
			v2f vert ( appdata v )
			{
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.ase_color = v.ase_color;
				o.ase_texcoord.xy = v.ase_texcoord.xy;
				
				//setting value to unused interpolator channels and avoid initialization warnings
				o.ase_texcoord.zw = 0;
				
				v.vertex.xyz +=  float3(0,0,0) ;
				o.vertex = UnityObjectToClipPos(v.vertex);
				return o;
			}
			
			fixed4 frag (v2f i ) : SV_Target
			{
				fixed4 finalColor;
				float2 appendResult63 = (float2(_MainTex_Tiling_Offset.x , _MainTex_Tiling_Offset.y));
				float2 appendResult64 = (float2(_MainTex_Tiling_Offset.z , _MainTex_Tiling_Offset.w));
				float2 texCoord70 = i.ase_texcoord.xy * appendResult63 + appendResult64;
				float2 appendResult73 = (float2(( texCoord70.x + ( _Time.y * _Main_U_Speed ) ) , ( texCoord70.y + ( _Time.y * _Main_V_Speed ) )));
				float4 tex2DNode4 = tex2D( _MainTex, appendResult73 );
				float2 appendResult18 = (float2(_Dissolve_value , _Smoothness_value));
				float2 break19 = appendResult18;
				float temp_output_21_0 =  (( 0.0 - break19.y ) + ( break19.x - 0.0 ) * ( 1.0 - ( 0.0 - break19.y ) ) / ( 1.0 - 0.0 ) );
				float2 appendResult60 = (float2(_MaskTex_Tiling_Offset.x , _MaskTex_Tiling_Offset.y));
				float2 appendResult61 = (float2(_MaskTex_Tiling_Offset.z , _MaskTex_Tiling_Offset.w));
				float2 texCoord51 = i.ase_texcoord.xy * appendResult60 + appendResult61;
				float2 appendResult49 = (float2(( texCoord51.x + ( _Time.y * _Mask_U_Speed ) ) , ( texCoord51.y + ( _Time.y * _Mask_V_Speed ) )));
				float smoothstepResult12 = smoothstep( temp_output_21_0 , ( temp_output_21_0 + break19.y ) , ( 1.0 - tex2D( _MaskTex, appendResult49 ).r ));
				float temp_output_74_0 = ( i.ase_color.a * smoothstepResult12 );
				clip( temp_output_74_0 - _range);
				
				
				finalColor = ( i.ase_color * ( tex2DNode4 * _Front_Color ) );
				return finalColor;
			}
			ENDCG
		}

		
		Pass
		{
			Name "Back"
			
			CGINCLUDE
			#pragma target 3.0
			ENDCG
			Blend Off
			AlphaToMask Off
			Cull Front
			ColorMask RGBA
			ZWrite On
			ZTest LEqual
			Offset 0 , 0
			
			CGPROGRAM
			#define ASE_VERSION 19905

			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			#include "UnityShaderVariables.cginc"
			#define ASE_NEEDS_TEXTURE_COORDINATES0
			#define ASE_NEEDS_FRAG_COLOR
			#define ASE_NEEDS_FRAG_TEXTURE_COORDINATES0


			struct appdata
			{
				float4 vertex : POSITION;
				UNITY_VERTEX_INPUT_INSTANCE_ID
				float4 ase_color : COLOR;
				float4 ase_texcoord : TEXCOORD0;
			};
			
			struct v2f
			{
				float4 vertex : SV_POSITION;
				UNITY_VERTEX_OUTPUT_STEREO
				float4 ase_color : COLOR;
				float4 ase_texcoord : TEXCOORD0;
			};

			uniform sampler2D _MainTex;
			uniform float4 _MainTex_Tiling_Offset;
			uniform float _Main_U_Speed;
			uniform float _Main_V_Speed;
			uniform float4 _Back_Color;
			uniform float _Dissolve_value;
			uniform float _Smoothness_value;
			uniform sampler2D _MaskTex;
			uniform float4 _MaskTex_Tiling_Offset;
			uniform float _Mask_U_Speed;
			uniform float _Mask_V_Speed;
			uniform float _range;

			
			v2f vert ( appdata v )
			{
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.ase_color = v.ase_color;
				o.ase_texcoord.xy = v.ase_texcoord.xy;
				
				//setting value to unused interpolator channels and avoid initialization warnings
				o.ase_texcoord.zw = 0;
				
				v.vertex.xyz +=  float3(0,0,0) ;
				o.vertex = UnityObjectToClipPos(v.vertex);
				return o;
			}
			
			fixed4 frag (v2f i ) : SV_Target
			{
				fixed4 finalColor;
				float2 appendResult63 = (float2(_MainTex_Tiling_Offset.x , _MainTex_Tiling_Offset.y));
				float2 appendResult64 = (float2(_MainTex_Tiling_Offset.z , _MainTex_Tiling_Offset.w));
				float2 texCoord70 = i.ase_texcoord.xy * appendResult63 + appendResult64;
				float2 appendResult73 = (float2(( texCoord70.x + ( _Time.y * _Main_U_Speed ) ) , ( texCoord70.y + ( _Time.y * _Main_V_Speed ) )));
				float4 tex2DNode4 = tex2D( _MainTex, appendResult73 );
				float2 appendResult18 = (float2(_Dissolve_value , _Smoothness_value));
				float2 break19 = appendResult18;
				float temp_output_21_0 =  (( 0.0 - break19.y ) + ( break19.x - 0.0 ) * ( 1.0 - ( 0.0 - break19.y ) ) / ( 1.0 - 0.0 ) );
				float2 appendResult60 = (float2(_MaskTex_Tiling_Offset.x , _MaskTex_Tiling_Offset.y));
				float2 appendResult61 = (float2(_MaskTex_Tiling_Offset.z , _MaskTex_Tiling_Offset.w));
				float2 texCoord51 = i.ase_texcoord.xy * appendResult60 + appendResult61;
				float2 appendResult49 = (float2(( texCoord51.x + ( _Time.y * _Mask_U_Speed ) ) , ( texCoord51.y + ( _Time.y * _Mask_V_Speed ) )));
				float smoothstepResult12 = smoothstep( temp_output_21_0 , ( temp_output_21_0 + break19.y ) , ( 1.0 - tex2D( _MaskTex, appendResult49 ).r ));
				float temp_output_74_0 = ( i.ase_color.a * smoothstepResult12 );
				clip( temp_output_74_0 - _range);
				
				
				finalColor = ( i.ase_color * ( tex2DNode4 * _Back_Color ) );
				return finalColor;
			}
			ENDCG
		}
		
	}
	CustomEditor "AmplifyShaderEditor.MaterialInspector"
	
	Fallback Off
}
/*ASEBEGIN
Version=19905
Node;AmplifyShaderEditor.Vector4Node, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;52;-3056,112;Inherit;False;Property;_MaskTex_Tiling_Offset;MaskTex_Tiling_Offset;7;0;Create;True;0;0;0;False;0;False;1,1,0,0;1,3,0,0;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.Vector4Node, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;62;-3088,-640;Inherit;False;Property;_MainTex_Tiling_Offset;MainTex_Tiling_Offset;3;0;Create;True;0;0;0;False;0;False;1,1,0,0;1,1,0,0;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;60;-2800,80;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;61;-2800,192;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleTimeNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;38;-2576,-176;Inherit;False;1;0;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;42;-2704,-48;Inherit;False;Property;_Mask_U_Speed;Mask_U_Speed;8;0;Create;True;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;45;-2560,304;Inherit;False;Property;_Mask_V_Speed;Mask_V_Speed;9;0;Create;True;0;0;0;False;0;False;0;-2;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleTimeNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;65;-2567.416,-877.8085;Inherit;False;1;0;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;63;-2752,-672;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;64;-2752,-544;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;66;-2695.416,-749.8085;Inherit;False;Property;_Main_U_Speed;Main_U_Speed;4;0;Create;True;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;67;-2576,-416;Inherit;False;Property;_Main_V_Speed;Main_V_Speed;5;0;Create;True;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;44;-2320,240;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;43;-2272,-16;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;51;-2592,80;Inherit;False;0;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;68;-2311.416,-461.8085;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;69;-2263.416,-717.8085;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;70;-2583.416,-621.8085;Inherit;False;0;-1;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;16;-2672,480;Inherit;False;Property;_Dissolve_value;Dissolve_value;10;0;Create;True;0;0;0;False;0;False;0.7734768;0.741;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;17;-2656,576;Float;False;Property;_Smoothness_value;Smoothness_value;11;0;Create;True;0;0;0;False;0;False;1;0.367;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;46;-2096,-96;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;47;-2160,160;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;71;-2087.416,-797.8085;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;72;-2151.416,-541.8085;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;18;-2336,496;Inherit;True;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.TexturePropertyNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;10;-2000,-368;Inherit;True;Property;_MaskTex;MaskTex;6;1;[NoScaleOffset];Create;True;0;0;0;False;0;False;None;e09e3078423fcef4b9b29ef3ae0f2237;False;white;Auto;Texture2D;False;-1;0;2;SAMPLER2D;0;SAMPLERSTATE;1
Node;AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;49;-1888,176;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.TexturePropertyNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;3;-2224,-912;Inherit;True;Property;_MainTex;MainTex;2;1;[NoScaleOffset];Create;True;0;0;0;False;0;False;3784e7df0b3a15b4ba6a470125571686;ebc6a1c4d65180a49971ca3021a84faa;False;white;Auto;Texture2D;False;-1;0;2;SAMPLER2D;0;SAMPLERSTATE;1
Node;AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;73;-1856,-544;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleSubtractOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;20;-1680,496;Inherit;True;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.BreakToComponentsNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;19;-2064,528;Inherit;True;FLOAT2;1;0;FLOAT2;0,0;False;16;FLOAT;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT;5;FLOAT;6;FLOAT;7;FLOAT;8;FLOAT;9;FLOAT;10;FLOAT;11;FLOAT;12;FLOAT;13;FLOAT;14;FLOAT;15
Node;AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;9;-1712,-64;Inherit;True;Property;_TextureSample1;Texture Sample 1;1;0;Create;True;0;0;0;False;0;False;-1;None;None;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;False;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.ColorNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;23;-1248,-240;Inherit;False;Property;_Back_Color;Back_Color;1;1;[HDR];Create;True;0;0;0;False;0;False;0.03212547,0,1,0;0.2641509,0,0.04282588,1;True;True;0;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;4;-1568,-736;Inherit;True;Property;_TextureSample0;Texture Sample 0;7;0;Create;True;0;0;0;False;0;False;-1;3784e7df0b3a15b4ba6a470125571686;3784e7df0b3a15b4ba6a470125571686;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;False;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.OneMinusNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;11;-1376,0;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.TFHCRemapNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;21;-1488,304;Inherit;False;5;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;3;FLOAT;0;False;4;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;22;-1296,528;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.VertexColorNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;7;-1104,-880;Inherit;True;0;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;24;-992,-320;Inherit;True;2;2;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SmoothstepOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;12;-1024,64;Inherit;True;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;35;-688,352;Inherit;False;Property;_range;range;12;0;Create;True;0;0;0;False;0;False;0.5;0.004;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;25;-704,-368;Inherit;True;2;2;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;74;-512,0;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.ColorNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;8;-1328,-544;Inherit;False;Property;_Front_Color;Front_Color;0;1;[HDR];Create;True;0;0;0;False;0;False;1,0.6823899,0.6823899,0;47.93726,3.768642,3.768642,0;True;True;0;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.ClipNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;34;-160,112;Inherit;False;3;0;COLOR;0,0,0,0;False;1;FLOAT;0;False;2;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;5;-1072,-624;Inherit;True;2;2;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;6;-736,-688;Inherit;True;2;2;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.ClipNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;36;-128,-304;Inherit;False;3;0;COLOR;0,0,0,0;False;1;FLOAT;0;False;2;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.StickyNoteNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;76;-208,-1056;Inherit;False;740.5889;572.1957;New Note;;1,1,1,1;2026-12-09$앞뒷면 컬러 다른 셰이더용 $원형 흙먼지;0;0
Node;AmplifyShaderEditor.TemplateMultiPassMasterNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;32;144,-112;Float;False;False;-1;3;AmplifyShaderEditor.MaterialInspector;0;13;New Amplify Shader;003dfa9c16768d048b74f75c088119d8;True;Second;0;1;Back;2;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;True;1;RenderType=Opaque=RenderType;False;False;0;True;True;0;1;False;;0;False;;0;5;False;;10;False;;True;0;False;;0;False;;False;False;False;False;False;False;False;False;False;True;0;False;;True;True;1;False;;False;True;True;True;True;True;0;False;;False;False;False;False;False;False;False;True;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;False;True;1;False;;True;3;False;;True;True;0;False;;0;False;;True;0;True;2;False;0;;0;0;Standard;0;False;0
Node;AmplifyShaderEditor.TemplateMultiPassMasterNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;31;96,-384;Float;False;True;-1;3;AmplifyShaderEditor.MaterialInspector;0;13;_TA_shader/Test_hurricain;003dfa9c16768d048b74f75c088119d8;True;First;0;0;First;2;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;True;1;RenderType=TransparentCutout=RenderType;False;False;0;True;True;0;1;False;;0;False;;0;5;False;;10;False;;True;0;False;;0;False;;False;False;False;False;False;False;False;False;False;True;0;False;;False;True;0;False;;False;True;True;True;True;True;0;False;;False;False;False;False;False;False;False;True;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;False;True;1;False;;True;3;False;;True;True;0;False;;0;False;;True;0;True;2;False;0;;0;0;Standard;0;0;2;True;True;False;;False;0
WireConnection;60;0;52;1
WireConnection;60;1;52;2
WireConnection;61;0;52;3
WireConnection;61;1;52;4
WireConnection;63;0;62;1
WireConnection;63;1;62;2
WireConnection;64;0;62;3
WireConnection;64;1;62;4
WireConnection;44;0;38;0
WireConnection;44;1;45;0
WireConnection;43;0;38;0
WireConnection;43;1;42;0
WireConnection;51;0;60;0
WireConnection;51;1;61;0
WireConnection;68;0;65;0
WireConnection;68;1;67;0
WireConnection;69;0;65;0
WireConnection;69;1;66;0
WireConnection;70;0;63;0
WireConnection;70;1;64;0
WireConnection;46;0;51;1
WireConnection;46;1;43;0
WireConnection;47;0;51;2
WireConnection;47;1;44;0
WireConnection;71;0;70;1
WireConnection;71;1;69;0
WireConnection;72;0;70;2
WireConnection;72;1;68;0
WireConnection;18;0;16;0
WireConnection;18;1;17;0
WireConnection;49;0;46;0
WireConnection;49;1;47;0
WireConnection;73;0;71;0
WireConnection;73;1;72;0
WireConnection;20;1;19;1
WireConnection;19;0;18;0
WireConnection;9;0;10;0
WireConnection;9;1;49;0
WireConnection;4;0;3;0
WireConnection;4;1;73;0
WireConnection;11;0;9;1
WireConnection;21;0;19;0
WireConnection;21;3;20;0
WireConnection;22;0;21;0
WireConnection;22;1;19;1
WireConnection;24;0;4;0
WireConnection;24;1;23;0
WireConnection;12;0;11;0
WireConnection;12;1;21;0
WireConnection;12;2;22;0
WireConnection;25;0;7;0
WireConnection;25;1;24;0
WireConnection;74;0;7;4
WireConnection;74;1;12;0
WireConnection;34;0;25;0
WireConnection;34;1;74;0
WireConnection;34;2;35;0
WireConnection;5;0;4;0
WireConnection;5;1;8;0
WireConnection;6;0;7;0
WireConnection;6;1;5;0
WireConnection;36;0;6;0
WireConnection;36;1;74;0
WireConnection;36;2;35;0
WireConnection;32;0;34;0
WireConnection;31;0;36;0
ASEEND*/
//CHKSM=35C6888704E47346271711EEC99409F381B90216
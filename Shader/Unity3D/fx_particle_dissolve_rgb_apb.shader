// Made with Amplify Shader Editor v1.9.9.5
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "[Excel_VFX]/fx_particle_dissolve_rgb_apb**"
{
	Properties
	{
		_Cutoff( "Mask Clip Value", Float ) = 0.5
		_main_tex( "Main Texture", 2D ) = "white" {}
		_noise_tex( "Mask_Texture", 2D ) = "white" {}
		[Toggle( _MASKTEXINVENT_ON )] _MaskTexInvent( "MaskTex Invent", Float ) = 0
		_EmissiveVal( "Emissive Val", Range( 0, 1 ) ) = 0
		_EmissionColor( "Emission Color", Color ) = ( 0, 0, 0, 0 )
		_EmissiveTexture( "Emissive Texture", 2D ) = "black" {}
		[HideInInspector] _texcoord( "", 2D ) = "white" {}
		[HideInInspector] __dirty( "", Int ) = 1
	}

	SubShader
	{
		Tags{ "RenderType" = "Transparent"  "Queue" = "Transparent+0" "IsEmissive" = "true"  }
		Cull Back
		Blend SrcAlpha OneMinusSrcAlpha , SrcAlpha OneMinusSrcAlpha
		
		CGPROGRAM
		#pragma target 3.0
		#pragma shader_feature_local _MASKTEXINVENT_ON
		#define ASE_VERSION 19905
		#pragma surface surf Unlit keepalpha noshadow 
		struct Input
		{
			float2 uv_texcoord;
			float4 vertexColor : COLOR;
		};

		uniform float _EmissiveVal;
		uniform float4 _EmissionColor;
		uniform sampler2D _EmissiveTexture;
		uniform float4 _EmissiveTexture_ST;
		uniform sampler2D _main_tex;
		uniform float4 _main_tex_ST;
		uniform sampler2D _noise_tex;
		uniform float4 _noise_tex_ST;
		uniform float _Cutoff = 0.5;

		inline half4 LightingUnlit( SurfaceOutput s, half3 lightDir, half atten )
		{
			return half4 ( 0, 0, 0, s.Alpha );
		}

		void surf( Input i , inout SurfaceOutput o )
		{
			float2 uv_EmissiveTexture = i.uv_texcoord * _EmissiveTexture_ST.xy + _EmissiveTexture_ST.zw;
			float2 uv_main_tex = i.uv_texcoord * _main_tex_ST.xy + _main_tex_ST.zw;
			float4 tex2DNode12 = tex2D( _main_tex, uv_main_tex );
			float4 appendResult33 = (float4(tex2DNode12.r , tex2DNode12.g , tex2DNode12.b , 0.0));
			float4 appendResult37 = (float4(i.vertexColor.r , i.vertexColor.g , i.vertexColor.b , 0.0));
			o.Emission = ( ( _EmissiveVal * _EmissionColor * tex2D( _EmissiveTexture, uv_EmissiveTexture ) ) + ( appendResult33 * appendResult37 ) ).rgb;
			o.Alpha = 1;
			float2 uv_noise_tex = i.uv_texcoord * _noise_tex_ST.xy + _noise_tex_ST.zw;
			float4 tex2DNode4 = tex2D( _noise_tex, uv_noise_tex );
			float4 appendResult29 = (float4(tex2DNode4.r , tex2DNode4.g , tex2DNode4.b , 0.0));
			#ifdef _MASKTEXINVENT_ON
				float4 staticSwitch36 = appendResult29;
			#else
				float4 staticSwitch36 = ( 1.0 - appendResult29 );
			#endif
			clip( ( staticSwitch36 +  (-0.6 + ( i.vertexColor.a - 0.0 ) * ( 0.6 - -0.6 ) / ( 1.0 - 0.0 ) ) ).x - _Cutoff );
		}

		ENDCG
	}
	Fallback Off
	CustomEditor "AmplifyShaderEditor.MaterialInspector"
}
/*ASEBEGIN
Version=19905
Node;AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;27;-1570.397,204.6389;Inherit;False;0;4;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;4;-1320.98,173.0384;Inherit;True;Property;_noise_tex;Mask_Texture;2;0;Create;False;0;0;0;False;0;False;-1;5e5970b811f059c489afd42b85d8a537;5e5970b811f059c489afd42b85d8a537;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;False;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;1;-1603.28,-219.5465;Inherit;True;0;12;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;29;-1007.357,208.4979;Inherit;False;FLOAT4;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.VertexColorNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;2;-1333.796,516.681;Inherit;False;0;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;12;-1232.679,-154.0802;Inherit;True;Property;_main_tex;Main Texture;1;0;Create;False;0;0;0;False;0;False;-1;f5de84fb98f3aa14b805d3c4636636c5;f5de84fb98f3aa14b805d3c4636636c5;True;0;False;white;Auto;False;Object;-1;Auto;Texture2D;False;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.TextureCoordinatesNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;49;-530.1382,-435.0054;Inherit;False;0;41;2;3;2;SAMPLER2D;;False;0;FLOAT2;1,1;False;1;FLOAT2;0,0;False;5;FLOAT2;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;33;-779.8378,-129.5017;Inherit;True;FLOAT4;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.OneMinusNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;28;-747.1525,104.2216;Inherit;True;1;0;FLOAT4;0,0,0,0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.DynamicAppendNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;37;-1043.399,440.4757;Inherit;False;FLOAT4;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.ColorNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;38;-107.9024,-634.7082;Inherit;False;Property;_EmissionColor;Emission Color;5;0;Create;True;0;0;0;False;0;False;0,0,0,0;1,1,1,1;True;True;0;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.RangedFloatNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;48;-149.8606,-749.0011;Inherit;False;Property;_EmissiveVal;Emissive Val;4;0;Create;True;0;0;0;False;0;False;0;0.5;0;1;0;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;41;-176.9271,-441.9295;Inherit;True;Property;_EmissiveTexture;Emissive Texture;6;0;Create;True;0;0;0;False;0;False;-1;None;3a9630001af0b9949a9225da716c2f61;True;0;False;black;Auto;False;Object;-1;Auto;Texture2D;False;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;6;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4;FLOAT3;5
Node;AmplifyShaderEditor.StaticSwitch, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;36;-565.412,338.7612;Inherit;False;Property;_MaskTexInvent;MaskTex Invent;3;0;Create;True;0;0;0;False;0;False;0;0;0;True;;Toggle;2;Key0;Key1;Create;True;True;All;9;1;FLOAT4;0,0,0,0;False;0;FLOAT4;0,0,0,0;False;2;FLOAT4;0,0,0,0;False;3;FLOAT4;0,0,0,0;False;4;FLOAT4;0,0,0,0;False;5;FLOAT4;0,0,0,0;False;6;FLOAT4;0,0,0,0;False;7;FLOAT4;0,0,0,0;False;8;FLOAT4;0,0,0,0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.TFHCRemapNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;22;-659.3447,560.3321;Inherit;False;5;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;3;FLOAT;-0.6;False;4;FLOAT;0.6;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;47;247.2796,-578.9834;Inherit;False;3;3;0;FLOAT;0;False;1;COLOR;0,0,0,0;False;2;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;34;-16.63599,-174.8382;Inherit;True;2;2;0;FLOAT4;0,0,0,0;False;1;FLOAT4;0,0,0,0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;8;-161.2478,350.4259;Inherit;True;2;2;0;FLOAT4;0,0,0,0;False;1;FLOAT;0;False;1;FLOAT4;0
Node;AmplifyShaderEditor.SimpleAddOpNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;43;358.288,-231.0392;Inherit;True;2;2;0;COLOR;0,0,0,0;False;1;FLOAT4;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.StandardSurfaceOutputNode, AmplifyShaderEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null;0;607.5484,21.66524;Float;False;True;-1;2;AmplifyShaderEditor.MaterialInspector;0;0;Unlit;[Excel_VFX]/fx_particle_dissolve_rgb_apb**;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;Back;0;False;;0;False;;False;0;False;;0;False;;False;0;Custom;0.5;True;False;0;True;Transparent;;Transparent;All;14;all;True;True;True;True;0;False;;False;0;False;;255;False;;255;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;0;False;;False;2;15;10;25;False;0.5;False;2;5;False;;10;False;;2;5;False;;10;False;;0;False;;0;False;;0;False;0;0,0,0,0;VertexOffset;True;False;Cylindrical;False;True;Relative;0;;0;-1;-1;-1;0;False;0;0;False;;-1;0;False;;0;0;0;False;0.1;False;;0;False;;False;16;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;2;FLOAT3;0,0,0;False;3;FLOAT;0;False;4;FLOAT;0;False;6;FLOAT3;0,0,0;False;7;FLOAT3;0,0,0;False;8;FLOAT;0;False;9;FLOAT;0;False;10;FLOAT;0;False;13;FLOAT3;0,0,0;False;11;FLOAT3;0,0,0;False;12;FLOAT3;0,0,0;False;16;FLOAT4;0,0,0,0;False;14;FLOAT4;0,0,0,0;False;15;FLOAT3;0,0,0;False;0
WireConnection;4;1;27;0
WireConnection;29;0;4;1
WireConnection;29;1;4;2
WireConnection;29;2;4;3
WireConnection;12;1;1;0
WireConnection;33;0;12;1
WireConnection;33;1;12;2
WireConnection;33;2;12;3
WireConnection;28;0;29;0
WireConnection;37;0;2;1
WireConnection;37;1;2;2
WireConnection;37;2;2;3
WireConnection;41;1;49;0
WireConnection;36;1;28;0
WireConnection;36;0;29;0
WireConnection;22;0;2;4
WireConnection;47;0;48;0
WireConnection;47;1;38;0
WireConnection;47;2;41;0
WireConnection;34;0;33;0
WireConnection;34;1;37;0
WireConnection;8;0;36;0
WireConnection;8;1;22;0
WireConnection;43;0;47;0
WireConnection;43;1;34;0
WireConnection;0;2;43;0
WireConnection;0;10;8;0
ASEEND*/
//CHKSM=0C9FE4E9E852A843C510E85A2A4F302ACB5CFF09
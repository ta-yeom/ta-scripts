// sRGB off(gamma off)

string ParamID = "0x0";

float Script : STANDARDSGLOBAL <
	string UIWidget = "none";
	string ScriptClass = "object";
	string ScriptOrder = "standard";
	string ScriptOutput = "color";
	string Script = "Technique=Main;";
> = 0.8;

cbuffer everyFrame
{
	matrix World			:	WORLD;
	matrix WorldI			:	WORLDINVERSE;
	matrix WorldIT			: 	WORLDINVERSETRANSPOSE;
	matrix ViewI			:	VIEWINVERSE;
	matrix Projection 		: 	PROJECTION;
	matrix WorldView 		: 	WORLDVIEW;
	matrix WorldViewIT		:	WORLDVIEWINVERSETRANSPOSE;
	matrix ViewProj			:   VIEWPROJECTION;
	matrix WorldViewProj	: 	WORLDVIEWPROJ;

	float4 WorldCameraPos	:	WORLDCAMERAPOSITION;
};


/// Point Lamp 0 ////////////
float3 Lamp0Pos : POSITION <
	string Object = "PointLight0";
	string UIName = "Light Color";
	string Space = "World";
	int refID = 0;
> = { -0.5f,2.0f,1.25f };

#ifdef _MAX_
float3 Lamp0Color : LIGHTCOLOR
<
	int LightRef = 0; 
string UIWidget = "None";
> = float3(1.0f, 1.0f, 1.0f);
#else
float3 Lamp0Color : Specular <
	string UIName = "Lamp 0";
	string Object = "Pointlight0";
	string UIWidget = "Color";
> = { 1.0f,1.0f,1.0f };
#endif

// light direction 
float3 lightDir : Direction <
	string UIName = "Light Direction";
	string Object = "TargetLight";
	string Space = "World";
> = { -0.577, -0.577, 0.577 };

//float _Height
//<
//	string UIName = " Object Pelvis Height";
//	float UIMin = 0.0f;
//	float UIMax = 1.0f;
//	float UIStep = 0.01f;
//> = 0.8;

bool _Specular
<
	string UIName = "Specular Enable";
> = true;

bool _RimLight
<
	string UIName = "RimLight Enable";
> = true;


///// OUTLINE /////////////////////
bool _Outline
<
	string UIName = "Outline Enable";
> = true;

float4 _OutlineColor
<
	string UIName = "Outline Color";
	string UIWidget = "Color";
> = float4(0.0f, 0.0f, 0.0f, 1.0f);

float _OutlineWidth
<
	string UIName = "Outline Width (0~1)";
	float UIMin = 0.0f;
	float UIMax = 1.0f;
	float UIStep = 0.01f;
> = 0.16f;

//////// COLOR & TEXTURE /////////////////////
float4 _AlbedoColor
<
	string UIName = "Albedo Color";
	string UIWidget = "Color";
> = float4(0.5f, 0.5f, 0.5f, 1.0f);

Texture2D <float4> g_DiffuseTexture
<
	string UIName = "Diffuse Texture";
	string ResourceType = "2D";
>;
Texture2D <float4> g_SSSTexture
<
	string UIName = "SSS Texture";
	string ResourceType = "2D";
>;

Texture2D <float4> g_MaskTexture
<
	string UIName = "Mask Texture";
	string ResourceType = "2D";
>;

float3 _Maskcolor_r
<
	string UIName = "R channel color";
	string UIWidget = "Color";
> = float4(1.0f, 1.0f, 1.0f, 1.0f);

float3 _Maskcolor_g
<
	string UIName = "G channel color";
	string UIWidget = "Color";
> = float3(1.0f, 1.0f, 1.0f);

float3 _Maskcolor_b
<
	string UIName = "B channel color";
	string UIWidget = "Color";
> = float3(1.0f, 1.0f, 1.0f);

float3 _Maskcolor_a
<
	string UIName = "A channel color";
	string UIWidget = "Color";
> = float3(1.0f, 1.0f, 1.0f);

Texture2D <float4> g_MatcapTexture
<
	string UIName = "Matcap Texture";
	string ResourceType = "2D";
>;

//[sampler2D]
SamplerState g_DiffuseSampler
{
	MinFilter = Linear;
	MagFilter = Linear;
	MipFilter = Linear;
	AddressU = Wrap;
	AddressV = Wrap;
};

SamplerState g_SSSSampler
{
	MinFilter = Linear;
	MagFilter = Linear;
	MipFilter = Linear;
	AddressU = Wrap;
	AddressV = Wrap;
};

SamplerState g_MaskSampler
{
	MinFilter = Linear;
	MagFilter = Linear;
	MipFilter = Linear;
	AddressU = Wrap;
	AddressV = Wrap;
};

SamplerState g_MatcapSampler
{
	MinFilter = Linear;
	MagFilter = Linear;
	MipFilter = Linear;
	AddressU = Wrap;
	AddressV = Wrap;
};


RasterizerState FrontCull
{
	CullMode = FRONT;
};

RasterizerState BackCull
{
	CullMode = BACK;
};

#ifdef _MAX_
int texcoord0 : Texcoord
<
	int Texcoord = 0;
	int MapChannel = 1;
	string UIWidget = "None";
> ;

int texcoord1 : Texcoord
<
	int Texcoord = 1;
	int MapChannel = 0;
	string UIWidget = "None";
> ;

int texcoord2 : Texcoord
<
	int Texcoord = 2;
	int MapChannel = -2;
	string UIWidget = "None";
> ;

int texcoord3 : Texcoord
<
	int Texcoord = 3;
	int MapChannel = -1;
	string UIWidget = "None";
> ;
#endif

struct appdata
{
	float4 Position		: POSITION;
	float3 Normal		: NORMAL;

	float2 UV0			: TEXCOORD0;
	float3 Color		: TEXCOORD1;
	float3 Alpha		: TEXCOORD2;
	float3 Illum		: TEXCOORD3;
	float2 UV1			: TEXCOORD4;
};


struct v2f
{
	float4 Pos			: SV_Position;
	float4 UV0			: TEXCOORD0;
	float4 UV1			: TEXCOORD1;

	float3 N 			: TEXCOORD3;
	float3 V 			: TEXCOORD4;
	float3 L 			: TEXCOORD5;
	float3 worldPos		: TEXCOORD6;
	float3 objectPos	: TEXCOORD7;
	float3 objectNor	: TEXCOORD8;
	float3 viewNor		: TEXCOORD9;
};

struct v2f_base
{
	float4 Position     : POSITION;
};

v2f std_VS(appdata v)
{
	v2f o = (v2f)0;

	float3 worldPos = mul(float4(v.Position.xyz, 1), World).xyz;
	float3 worldNor = mul(v.Normal, (float3x3)WorldIT).xyz;

	o.Pos = mul(float4(v.Position.xyz, 1), WorldViewProj);

	o.N = worldNor;
	o.V = normalize(WorldCameraPos - worldPos);
	o.L = lightDir;

	o.worldPos = worldPos;
	
	float4x4 transMat = {
		{0.0, 0.0, 1.0, 0.0 },
		{0.0, -1.0, 0.0, 0.0},
		{-1.0, 0.0, 0.0, 0.0},
		{0.0, 0.0, 0.0, 1.0}
	}; // unity <-> 3d max 

	o.objectPos = mul(float4(v.Position.xyz / 100.0, 1), transMat);
	o.objectNor = mul(v.Normal, (float3x3)transMat);
	o.viewNor = mul(v.Normal, (float3x3)WorldViewIT).xyz;

	float4 color;
	color.rgb = v.Color * v.Illum;
	color.a = v.Alpha.x;
	o.UV0.z = color.r;
	o.UV0.a = color.g;
	o.UV1.z = color.b;
	o.UV1.a = color.a;

	o.UV0.xy = v.UV0.xy;
	o.UV1.xy = v.UV1.xy;

	return o;
}

void Unity_Blend_SoftLight_float3(float3 Base, float3 Blend, float Opacity, out float3 Out)
{
	float3 result1 = 2.0 * Base * Blend + Base * Base * (1.0 - 2.0 * Blend);
	float3 result2 = sqrt(Base) * (2.0 * Blend - 1.0) + 2.0 * Base * (1.0 - Blend);
	float3 zeroOrOne = step(0.5, Blend);
	Out = result2 * zeroOrOne + (1 - zeroOrOne) * result1;
	Out = lerp(Base, Out, Opacity);
}

void Unity_Blend_Overlay_float3(float3 Base, float3 Blend, float Opacity, out float3 Out)
{
	float3 result1 = 1.0 - 2.0 * (1.0 - Base) * (1.0 - Blend);
	float3 result2 = 2.0 * Base * Blend;
	float3 zeroOrOne = step(Base, 0.5);
	Out = result2 * zeroOrOne + (1 - zeroOrOne) * result1;
	Out = lerp(Base, Out, Opacity);
}

void Unity_Hue_Normalized_float(float3 In, float Offset, out float3 Out)
{
	float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
	float4 P = lerp(float4(In.bg, K.wz), float4(In.gb, K.xy), step(In.b, In.g));
	float4 Q = lerp(float4(P.xyw, In.r), float4(In.r, P.yzx), step(P.x, In.r));
	float D = Q.x - min(Q.w, Q.y);
	float E = 1e-10;
	float3 hsv = float3(abs(Q.z + (Q.w - Q.y) / (6.0 * D + E)), D / (Q.x + E), Q.x);

	float hue = hsv.x + Offset;
	hsv.x = (hue < 0)
		? hue + 1
		: (hue > 1)
		? hue - 1
		: hue;

	// HSV to RGB
	float4 K2 = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
	float3 P2 = abs(frac(hsv.xxx + K2.xyz) * 6.0 - K2.www);
	Out = hsv.z * lerp(K2.xxx, saturate(P2 - K2.xxx), hsv.y);
}

void Unity_Saturation_float(float3 In, float Saturation, out float3 Out)
{
	float luma = dot(In, float3(0.2126729, 0.7151522, 0.0721750));
	Out = luma.xxx + Saturation.xxx * (In - luma.xxx);
}

float4 std_PS(v2f i) : SV_Target 
{
	float3 diffuseTex	= g_DiffuseTexture.Sample(g_DiffuseSampler, i.UV0.xy).xyz;
	float3 sssTex		= g_SSSTexture.Sample(g_SSSSampler, i.UV0.xy).xyz;
	float4 maskTex		= g_MaskTexture.Sample(g_MaskSampler, i.UV0.xy);
	float4 vertColor = float4(i.UV0.z, i.UV0.w, i.UV1.z, i.UV1.w);

	float3 L = normalize(i.L); //  +float3(0.0, 0.0, -0.7); // unity character shader              
	float3 V = normalize(i.V);
	float3 N = normalize(i.N);
	float3 H = normalize(L + V);
	
	float NdotH = saturate(dot(N, H));
	float NdotV = saturate(dot(N, V));
	float NdotL = saturate(dot(N, L) * 0.5 + 0.5);
	NdotL *= vertColor.a;
	
	// [masktex.g 삭제] 염만호
	//float oneMinusMaskG = 1 - maskTex.g;
    float oneMinusMaskG = 1 ;
	float directionNdotL = smoothstep(oneMinusMaskG, oneMinusMaskG + 0.02, NdotL);

	//[DIFFUSE]
	float3 diffuseTexVertSoftLight = 0;
	Unity_Blend_SoftLight_float3(diffuseTex, vertColor.aaa, 0.05, diffuseTexVertSoftLight);
	diffuseTexVertSoftLight = saturate(diffuseTexVertSoftLight);
	//여기 아래부터 편집 염만호
    //float3 _channelRed = maskTex.r, 0, 0) 
	
	//[컬러 배색 코드 편집용] 염만호
    
	//float3 mulDiffSSS = diffuseTex * sssTex  + _AlbedoColor.rgb ;
	//컬러 배색 코드 편집용 ] 염만호 end
	//------------------------
    // mask texture의 각 채널에 해당하는 색상 적용
    float3 baseColor = diffuseTex * sssTex + _AlbedoColor.rgb;
    	
    float3 maskedColorR = baseColor * _Maskcolor_r * maskTex.r;
    float3 maskedColorG = baseColor * _Maskcolor_g * maskTex.g;
    float3 maskedColorB = baseColor * _Maskcolor_b * maskTex.b;
    float3 maskedColorA = baseColor * _Maskcolor_a * maskTex.a;

// 모든 마스크 색상을 결합
    float3 _testcolor00 = lerp(baseColor, maskedColorR, maskTex.r);
    float3 _testcolor01 = lerp(_testcolor00, maskedColorG, maskTex.g);
    float3 _testcolor02 = lerp(_testcolor01, maskedColorB, maskTex.b);
    float3 _testcolor03 = lerp(_testcolor02, maskedColorA, maskTex.a);
		
	//float3 combinedMaskColor = maskedColorR + maskedColorG + maskedColorB + maskedColorA;

// 마스크가 없는 영역은 원래 색상 유지, 마스크 영역은 마스크 색상으로 대체
    float3 mulDiffSSS = _testcolor03;
    
	//--------------------------------------
	
	diffuseTexVertSoftLight = diffuseTexVertSoftLight * mulDiffSSS;
	//diffuseTexVertSoftLight = saturate(diffuseTexVertSoftLight) * 0.98;

	float3 SSSShadow = lerp(diffuseTexVertSoftLight, mulDiffSSS, vertColor.a);

	float3 lightColor = lerp(SSSShadow, diffuseTex * Lamp0Color, directionNdotL);
	//lightColor *= Lamp0Color; //         ɼ   ִ   κ .
	
	//[SPECULAR]
	float3 specular = float3(0, 0, 0);

	if (_Specular)
	{
				
		float specular2nd = abs(lerp(8, 43.8, 1));
		float blinnPow = 6.6 * pow(NdotH, specular2nd * 0.6); // 2st Specular Intensity = 4;

		
		float specular1st = lerp(0.85, 0.995, 1);
		float maxSpecular1st = lerp(0.03, 0.0009, specular1st) + specular1st;
		float specularSmooth = smoothstep(specular1st, maxSpecular1st, NdotH);
		
		specularSmooth *= 1;

		
		float saturationValue = lerp(0.0, 10.0, 1);
		
		float3 diffuseTexHue = float3(0, 0, 0);
		Unity_Hue_Normalized_float(diffuseTex, 0.03 * 3, diffuseTexHue);
		
		float3 diffuseHueSaturation = float3(0, 0, 0);
		Unity_Saturation_float(diffuseTexHue, saturationValue, diffuseHueSaturation);

		float spcularMix = lerp(specularSmooth, blinnPow, 0.15);
		specular = diffuseHueSaturation * spcularMix;
		specular *= directionNdotL;
		//아래주석 염만호
		//specular *= maskTex.b;
		//specular *= 1;
		specular *= 4.0 * 0.2;

/*
		float3 diffuseTexHue = float3(0, 0, 0);
		Unity_Hue_Normalized_float(diffuseTex, 0.03, diffuseTexHue);

		float saturationValue = lerp(0.0, 10.0, maskTex.r);

		float3 diffuseHueSaturation = float3(0, 0, 0);
		Unity_Saturation_float(diffuseTexHue, saturationValue, diffuseHueSaturation);



		float specular1st = lerp(0.85, 0.995, maskTex.a);
		float maxSpecular1st = lerp(0.03, 0.0009, specular1st) + specular1st;
		float specularSmooth = smoothstep(specular1st, maxSpecular1st, NdotH);
		specularSmooth *= maskTex.a;

		float specular2nd = lerp(8, 43.8, maskTex.a) * 0.6;
		float blinnPow = 4.0 * pow(NdotH, specular2nd);
		blinnPow *= 1.1f;

		float spcularMix = lerp(specularSmooth, blinnPow, 0.15);

		spcularMix *= diffuseHueSaturation;
		spcularMix *= 4.0 * 0.2;
		spcularMix *= directionNdotL;
		spcularMix *= maskTex.b;
*/
	}

	//[RIM]
	float rim = 0.0;

	if (_RimLight)
	{
		float rimDir = lerp(1 - NdotL, NdotL, 0.2);
		rimDir = pow(rimDir, 4);
		float rimStep = smoothstep(0.6, 0.65, 1 - NdotV);


		float3 camVec = WorldCameraPos - i.worldPos;
		camVec *= 0.03;
		camVec *= 0.001; // unity <-> 3dmax          ?

		float camDistMask = length(camVec);
		camDistMask = saturate(1 - camDistMask);

		float worldNorY = saturate(-N.z); // N.z == unity worldNor.y
		worldNorY = lerp(1, 0, worldNorY);
		worldNorY *= worldNorY;

		float objectNorY = 1 - abs(i.objectNor.y);
		objectNorY *= objectNorY;
		objectNorY *= 9.43;
		objectNorY += 0.24;
		objectNorY = saturate(objectNorY);

		float objectPosX = i.objectPos.x;
		objectPosX = 1 - objectPosX;
		objectPosX = pow(objectPosX, 3);
		objectPosX = saturate(objectPosX);

		float groundRimMask = worldNorY * objectNorY * objectPosX;

		rim = rimDir * rimStep;
		rim *= (1 - vertColor.g);
		rim = saturate(rim);
		rim *= camDistMask;
		rim *= smoothstep(0.8, 0.98, vertColor.a);
		rim *= groundRimMask;

		rim = pow(rim, 1 / 2.0);
	}

	float3 rimColor;
	rimColor = float3(rim, rim, rim);

	//[MatCap]
	float matcap = 0;

	float3 viewNor = normalize(i.viewNor);
	viewNor.y = -viewNor.y;
	float2 matcapUV = (viewNor * 0.5 + 0.5).xy;

	matcap = g_MatcapTexture.Sample(g_MatcapSampler, matcapUV).b;
	//염만호 편집
	//matcap *= maskTex.b;
	matcap *= 1;

	float3 blendOverlay = float3(0, 0, 0);
	Unity_Blend_Overlay_float3(lightColor, float3(matcap, matcap, matcap), 1, blendOverlay);
	
    float3 light = lerp(lightColor, blendOverlay, 1);
	light += specular;
	light += rimColor;
	
	//return float4(1,0,0,1);
	return float4(light, 1);
}

/////// OUTLINE
v2f_base std_VS2(appdata v)
{
	v2f_base o;

	float3 worldPos = mul(float4(v.Position.xyz, 1.0f), World).xyz;

	if (_Outline)
	{
		worldPos += normalize(mul(v.Normal, (float3x3)World)) * (_OutlineWidth *  v.Alpha.x);
	}

	o.Position = mul(float4(worldPos, 1.0f), ViewProj);
	return o;
}

float4 std_PS2(v2f_base IN) : SV_Target
{
	return _OutlineColor;
}

/////// Depth Test
v2f_base std_VS3(appdata v)
{
	v2f_base o;
	o.Position = mul(float4(v.Position.xyz, 1.0f), WorldViewProj);
	return o;
}

float4 std_PS3(v2f_base IN) : SV_Target
{
	return float4(0, 0, 0, 0);
}

DepthStencilState EnableDepth
{
	DepthEnable = TRUE;
	DepthWriteMask = ALL;
	DepthFunc = LESS_EQUAL;
};


///// TECHNIQUES /////////////////////////////
fxgroup dx11
{
technique11 Main_11 <
	string Script = "Pass=p0;";
> {
	pass p0 <
		string Script = "Draw=geometry;";
	>
	{
		SetRasterizerState(BackCull);
		SetDepthStencilState(EnableDepth, 0);
		SetVertexShader(CompileShader(vs_5_0,std_VS3()));
		SetGeometryShader(NULL);
		SetPixelShader(CompileShader(ps_5_0,std_PS3()));
	}

	pass p1 <
		string Script = "Draw=geometry;";
	>
	{
		SetRasterizerState(BackCull);
		SetVertexShader(CompileShader(vs_5_0, std_VS()));
		SetGeometryShader(NULL);
		SetPixelShader(CompileShader(ps_5_0, std_PS()));
	}

	pass p2 <
		string Script = "Draw=geometry;";
	>
	{
		SetRasterizerState(FrontCull);
		SetVertexShader(CompileShader(vs_5_0,std_VS2()));
		SetGeometryShader(NULL);
		SetPixelShader(CompileShader(ps_5_0,std_PS2()));
	}
}
}

fxgroup dx10
{
technique11 Main_10 <
	string Script = "Pass=p0;";
> {
	pass p0 <
		string Script = "Draw=geometry;";
	>
	{
		SetDepthStencilState(EnableDepth, 0);
		SetVertexShader(CompileShader(vs_4_0,std_VS3()));
		SetGeometryShader(NULL);
		SetPixelShader(CompileShader(ps_4_0,std_PS3()));
	}

	pass p1 <
		string Script = "Draw=geometry;";
	>
	{
		SetRasterizerState(BackCull);
		SetVertexShader(CompileShader(vs_4_0, std_VS()));
		SetGeometryShader(NULL);
		SetPixelShader(CompileShader(ps_4_0, std_PS()));
	}

	pass p2 <
		string Script = "Draw=geometry;";
	>
	{
		SetRasterizerState(FrontCull);
		SetVertexShader(CompileShader(vs_4_0,std_VS2()));
		SetGeometryShader(NULL);
		SetPixelShader(CompileShader(ps_4_0,std_PS2()));
	}
}
}
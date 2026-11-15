Shader "Tecuci/VHS Camera" {
 Properties { _MainTex("Image",2D)="white"{} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;float4 _MainTex_TexelSize;float _TapeTime;
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 fixed4 frag(v2f_img input):SV_Target {
 float2 uv=input.uv;float2 centre=uv-.5;uv+=centre*dot(centre,centre)*.012;
 float scanRow=floor(uv.y*420);float jitter=(hash(float2(scanRow,floor(_TapeTime*18)))-.5)*.00055;
 float band=1-smoothstep(.0,.018,abs(uv.y-frac(_TapeTime*.045)));uv.x+=jitter+band*sin(uv.y*85+_TapeTime*9)*.0011;
 float2 fringe=float2(abs(_MainTex_TexelSize.x)*.7,0);fixed3 color;
 color.r=tex2D(_MainTex,uv+fringe).r;color.g=tex2D(_MainTex,uv).g;color.b=tex2D(_MainTex,uv-fringe).b;
 float grain=(hash(floor(uv*float2(960,540))+floor(_TapeTime*24))-.5)*.01;
 float scan=1-.035*(.5+.5*sin(uv.y*540*6.28318));float luma=dot(color,float3(.299,.587,.114));color=lerp(luma.xxx,color,.89)*float3(1.015,1.005,.98);
 color=color*scan+grain+band*.012;color*=1-smoothstep(.16,.52,dot(centre,centre))*.16;
 return fixed4(saturate(color),1);
 }
 ENDCG
 }
 } FallBack Off
}

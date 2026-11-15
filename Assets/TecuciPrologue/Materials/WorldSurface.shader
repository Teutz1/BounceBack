Shader "Tecuci/World Surface" {
 Properties { _Color("Color",Color)=(1,1,1,1) _MainTex("Surface",2D)="white"{} _Scale("Meters scale",Float)=1 _Wainscot("Stairwell paint",Float)=0 }
 SubShader { Tags {"RenderType"="Opaque"} LOD 200
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex; fixed4 _Color; float _Scale,_Wainscot;
 struct Input {float3 worldPos;float3 worldNormal;};
 void surf(Input IN,inout SurfaceOutputStandard o){
 float3 w=pow(abs(IN.worldNormal),4);w/=max(w.x+w.y+w.z,.0001);
 float3 p=IN.worldPos*_Scale;
 fixed3 detail=tex2D(_MainTex,p.zy).rgb*w.x+tex2D(_MainTex,p.xz).rgb*w.y+tex2D(_MainTex,p.xy).rgb*w.z;
 float band=(frac((IN.worldPos.y+.02)/3)*3<1.08 && abs(IN.worldNormal.y)<.6)?_Wainscot:0;
 o.Albedo=detail*_Color.rgb*lerp(float3(1,1,1),float3(.55,.67,.62),band);o.Smoothness=.08;o.Metallic=0;o.Alpha=1;
 }
 ENDCG
 } FallBack "Diffuse"
}

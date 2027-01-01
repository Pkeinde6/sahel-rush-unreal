// Fabrique par fabriquer-shaders.py depuis export/formules.json : ne pas modifier ici.
#ifndef SAHEL_FORMULES
#define SAHEL_FORMULES
float3 f_sol(float2 P, float3 N1, float3 N2, float3 K, float3 A, float3 B)
{
float2 q=P/3.4; float2 i0=floor(q); float2 f0=q-i0; float a=9.0; float b=9.0; float h=0.0;
for(int y=-1;y<2;y++) for(int x=-1;x<2;x++){ float2 g=float2(float(x),float(y)); float2 u=i0+g; u=frac(sin(float2(dot(u,float2(127.1,311.7)),dot(u,float2(269.5,183.3))))*43758.5453); float d=length(g+0.15+0.7*u-f0); if(d<a){b=a;a=d;h=u.x;} else b=min(b,d); }
float e=(b-a)*1.7;
float l=dot(A,float3(0.333,0.333,0.333))/0.045;
float3 c=float3(0.118,0.117,0.116)*lerp(1.0,l,0.55)*(0.76+0.48*N2.g)*(0.96+0.08*h);
c*=lerp(1.0,0.84,step(0.80,h)*smoothstep(0.03,0.08,e));
c*=1.0-0.25*(1.0-smoothstep(0.01,0.04,e))*step(0.70,h);
float3 o=lerp(float3(0.125,0.122,0.118),float3(0.215,0.196,0.168),smoothstep(0.44,0.72,N2.r))*lerp(1.0,l,0.45)*(0.82+0.36*N1.r);
o=lerp(o,B*float3(0.85,0.80,0.74),smoothstep(0.64,0.84,N2.b)*0.40);
o=lerp(o,B*1.5,smoothstep(0.2,0.6,K.g));
o=lerp(o,float3(0.105,0.115,0.045)*(0.6+0.8*N1.g),smoothstep(0.3,0.6,K.b)*0.8);
return lerp(c,o,smoothstep(0.49,0.51,K.r));
}
float3 f_trottoir(float2 R, float2 Q, float3 T, float3 N1, float3 N2)
{
float be=Q.y>0.5?1.0:1.0-smoothstep(0.20,0.24,R.x);
float l=dot(T,float3(0.333,0.333,0.333))/0.30;
float3 pc=lerp(float3(0.285,0.272,0.250),float3(0.270,0.190,0.155),smoothstep(0.42,0.72,N2.g)*0.35)*lerp(0.85,l,0.35)*(0.74+0.52*N1.r);
float3 bc=float3(0.42,0.40,0.35);
if(R.y>0.5){ float ry=step(1.5,abs(frac(Q.x/6.0)-0.5)*6.0); bc=lerp(float3(0.62,0.585,0.52),R.y<1.5?float3(0.445,0.042,0.037):float3(0.105,0.314,0.565),ry); }
bc=lerp(bc,float3(0.300,0.285,0.255),smoothstep(0.50,0.66,N1.g*0.75+N2.r*0.25)*0.65);
return lerp(pc,bc,be);
}
float3 f_objet(float3 T, float3 V, float A, float3 C)
{
return T*V*(A>0.95?C:float3(1.0,1.0,1.0));
}
float3 f_feuille(float3 T, float3 V)
{
float g=dot(T,float3(0.3,0.6,0.1)); return lerp(float3(g,g,g),T,0.72)*float3(0.56,0.60,0.44)*pow(max(g,0.004)/0.20,-0.45)*lerp(0.80,1.06,V.z);
}
float3 f_facade(float3 T, float3 V, float3 C)
{
float3 c=T*V*C; float mx=max(c.r,max(c.g,c.b)); float s0=(mx-min(c.r,min(c.g,c.b)))/max(mx,0.001);
float w=smoothstep(0.70,0.93,s0)*step(c.b,c.g)*step(c.g,c.r)*(1.0-smoothstep(0.55,0.75,c.g/max(c.r,0.001)));
float lu=dot(c,float3(0.30,0.59,0.11)); c=lerp(c,lerp(lu*float3(1.10,0.98,0.84),c,0.38),w);
float l=dot(c,float3(0.30,0.59,0.11)); float k=l>0.34?(0.34+(l-0.34)*0.70)/l:1.0; return c*k;
}
float3 f_peint(float3 V)
{
float3 c=V; float l=dot(c,float3(0.30,0.59,0.11)); float k=l>0.34?(0.34+(l-0.34)*0.70)/l:1.0; return c*k;
}
float3 f_mur(float3 T, float3 V, float3 C, float3 N1, float3 N2, float H)
{
float3 c=T*V*C; float mx=max(c.r,max(c.g,c.b)); float s0=(mx-min(c.r,min(c.g,c.b)))/max(mx,0.001);
float w=smoothstep(0.70,0.93,s0)*step(c.b,c.g)*step(c.g,c.r)*(1.0-smoothstep(0.55,0.75,c.g/max(c.r,0.001)));
float lu=dot(c,float3(0.30,0.59,0.11)); c=lerp(c,lerp(lu*float3(1.10,0.98,0.84),c,0.38),w);
float l=dot(c,float3(0.30,0.59,0.11)); float k=l>0.34?(0.34+(l-0.34)*0.70)/l:1.0; c*=k;
float s=smoothstep(0.50,0.74,N1.r)*(0.35+0.65*smoothstep(0.35,0.62,N2.g));
c*=1.0-0.20*s;
c=lerp(c,c*float3(0.80,0.76,0.70),smoothstep(0.50,0.74,N2.r)*0.45);
c=lerp(c,dot(c,float3(0.30,0.59,0.11))*float3(1.12,1.05,0.95),smoothstep(0.50,0.72,N2.b)*0.45);
float b=(1.0-smoothstep(0.05,0.75+0.9*N1.g,H))*smoothstep(-0.6,0.0,H);
c=lerp(c,float3(0.150,0.112,0.074)*(0.7+0.6*N2.g),b*0.42);
return c;
}
#endif

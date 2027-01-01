// Fabrique par fabriquer-shaders.py depuis export/formules.json : ne pas modifier ici.
#ifndef SAHEL_FORMULES
#define SAHEL_FORMULES
float3 f_sol(float2 P, float3 N1, float3 N2, float3 K, float3 A, float3 B)
{
float2 q=P/3.4; float2 i0=floor(q); float2 f0=q-i0; float a=9.0; float b=9.0; float h=0.0;
for(int y=-1;y<2;y++) for(int x=-1;x<2;x++){ float2 g=float2(float(x),float(y)); float2 u=i0+g; u=frac(sin(float2(dot(u,float2(127.1,311.7)),dot(u,float2(269.5,183.3))))*43758.5453); float d=length(g+0.15+0.7*u-f0); if(d<a){b=a;a=d;h=u.x;} else b=min(b,d); }
float e=(b-a)*1.7;
float l=dot(A,float3(0.333,0.333,0.333))/0.045; float gr=clamp(l*0.5,0.0,1.0);
float3 s0=lerp(dot(B,float3(0.30,0.59,0.11))*float3(1.12,1.0,0.84),B,0.42);
float3 c=float3(0.122,0.119,0.115)*lerp(1.0,l,0.50)*(0.74+0.52*N2.g)*(0.97+0.06*h);
c*=1.0-0.30*(1.0-smoothstep(0.008,0.035,e+(N1.b-0.5)*0.03))*step(0.60,h);
c*=1.0-0.42*(1.0-smoothstep(0.004,0.016,abs(N1.b-0.52)))*smoothstep(0.50,0.60,N2.r);
float2 v=float2(P.x*0.955+P.y*0.296,P.y*0.955-P.x*0.296)/8.5; float2 iv=floor(v); float2 hv=frac(sin(float2(dot(iv,float2(41.3,289.1)),dot(iv,float2(157.7,73.9))))*24634.63);
float2 dv=abs(v-iv-0.35-0.3*hv)-float2(0.07+0.20*hv.y,0.06+0.13*hv.x); float dr=max(dv.x,dv.y)*8.5+(N1.r-0.5)*0.30;
float oui=step(0.66,frac(hv.x*7.13+hv.y*3.71)); float neuf=(1.0-smoothstep(-0.01,0.03,dr))*oui;
c=lerp(c,float3(0.066,0.066,0.068)*lerp(1.0,l,0.35)*(0.85+0.3*N2.r),neuf*0.80);
c*=1.0-0.40*(1.0-smoothstep(0.02,0.07,abs(dr)))*oui;
v=P/4.7; iv=floor(v); hv=frac(sin(float2(dot(iv,float2(12.9,78.2)),dot(iv,float2(93.9,67.3))))*43758.5453);
float dh=length(v-iv-0.25-0.5*hv)*4.7-(0.12+0.38*hv.y)+(N1.r-0.5)*0.9; c*=1.0-0.45*(1.0-smoothstep(-0.18,0.16,dh))*step(0.62,frac(hv.x*9.7+hv.y*5.3));
v=P/11.0; iv=floor(v); hv=frac(sin(float2(dot(iv,float2(63.7,10.9)),dot(iv,float2(36.3,94.7))))*43758.5453);
float dn=length(v-iv-0.25-0.5*hv)*11.0-(0.22+0.42*hv.x)+(N1.g-0.5)*1.5; float nid=step(0.55,frac(hv.x*5.9+hv.y*8.3));
c=lerp(c,s0*0.50*(0.55+0.45*smoothstep(0.02,0.30,-dn)),(1.0-smoothstep(-0.03,0.02,dn))*nid); c*=1.0-0.35*(1.0-smoothstep(0.0,0.35,dn))*smoothstep(-0.02,0.02,dn)*nid;
c=lerp(c,s0*0.62,smoothstep(0.50,0.72,N2.r*0.55+N1.r*0.45)*(1.0-0.75*gr)*0.50);
float3 o=lerp(float3(0.150,0.140,0.126),float3(0.235,0.208,0.172),smoothstep(0.42,0.70,N2.r))*lerp(1.0,l,0.45)*(0.78+0.44*N1.r);
o=lerp(o,s0*float3(0.90,0.86,0.80),smoothstep(0.50,0.82,N2.b+(N1.g-0.5)*0.5)*0.55);
o=lerp(o,s0*(1.15+0.35*N2.g),smoothstep(0.15,0.65,K.g+(N1.r-0.5)*0.35));
o=lerp(o,float3(0.105,0.115,0.045)*(0.6+0.8*N1.g),smoothstep(0.3,0.6,K.b+(N1.g-0.5)*0.3)*0.8);
return lerp(c,o,smoothstep(0.36,0.66,K.r+(N1.g-0.5)*0.45+(N2.b-0.5)*0.10+(0.5-gr)*0.22));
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
float3 f_mur(float3 T, float3 V, float3 C, float3 N1, float3 N2, float3 N3, float H)
{
float3 c=T*V*C; float mx=max(c.r,max(c.g,c.b)); float s0=(mx-min(c.r,min(c.g,c.b)))/max(mx,0.001);
float w=smoothstep(0.70,0.93,s0)*step(c.b,c.g)*step(c.g,c.r)*(1.0-smoothstep(0.55,0.75,c.g/max(c.r,0.001)));
float lu=dot(c,float3(0.30,0.59,0.11)); c=lerp(c,lerp(lu*float3(1.10,0.98,0.84),c,0.38),w);
float l=dot(c,float3(0.30,0.59,0.11)); float k=l>0.34?(0.34+(l-0.34)*0.70)/l:1.0; c*=k;
float s=smoothstep(0.50,0.74,N1.r)*(0.35+0.65*smoothstep(0.35,0.62,N2.g));
c*=1.0-0.20*s;
c=lerp(c,c*float3(0.80,0.76,0.70),smoothstep(0.50,0.74,N2.r)*0.45);
c=lerp(c,dot(c,float3(0.30,0.59,0.11))*float3(1.12,1.05,0.95),smoothstep(0.50,0.72,N2.b)*0.45);
float h=frac(sin(dot(floor(V*C*40.0),float3(12.99,78.23,37.7)))*437.58); float d=0.690-0.055*h*h;
float e=N3.r*0.55+N3.g*0.45+0.13*(1.0-smoothstep(0.1,1.5,H))+(N2.g-0.5)*0.34; float p=smoothstep(d,d+0.012,e);
c*=1.0-0.20*smoothstep(d-0.07,d,e)*(1.0-p);
c=lerp(c,float3(0.330,0.300,0.262)*(0.62+0.38*N3.b+0.35*N1.r)*(0.80+0.20*smoothstep(d+0.01,d+0.05,e)),p*0.72);
float b=(1.0-smoothstep(0.05,0.60+1.5*N1.g*N3.r*2.0,H))*smoothstep(-0.6,0.0,H);
c=lerp(c,float3(0.165,0.128,0.090)*(0.7+0.6*N2.g),b*0.52);
c=lerp(c,float3(0.400,0.315,0.220)*(0.7+0.5*N3.g),(1.0-smoothstep(0.02,0.16+0.30*N3.r,H))*0.60);
return c;
}
float3 f_toit(float3 c, float3 N)
{
float l=dot(c,float3(0.30,0.59,0.11)); float3 b=lerp(float3(0.300,0.275,0.240),c*0.62,0.30)*(0.72+0.50*N.g);
b*=1.0-0.42*smoothstep(0.52,0.72,N.r); return lerp(b,float3(0.285,0.205,0.130),0.35*smoothstep(0.45,0.70,N.b));
}
float3 f_sable(float2 S, float2 P, float3 V, float3 N1, float3 N2, float3 B, float R)
{
float3 c=float3(0.455,0.295,0.150)*(0.86+0.28*N2.g);
float g=dot(B,float3(0.333,0.333,0.333))/0.28; c*=lerp(1.0,g,0.45);
c=lerp(c,c*float3(1.14,1.03,0.90),clamp((N2.r-0.5)*2.5,0.0,1.0));
c*=1.0-0.20*V.b*smoothstep(0.35,0.75,N1.g);
float k=clamp(smoothstep(0.30,0.66,R)+0.75*smoothstep(0.42,0.68,N1.b*0.6+N2.b*0.4),0.0,1.0);
c=lerp(c,c*lerp(float3(0.66,0.65,0.64),float3(1.04,1.04,1.04),k)*(0.90+0.20*N1.r),V.r);
return lerp(c,float3(0.170,0.125,0.080)*(0.9+0.2*N1.g),V.g);
}
float3 f_lointain(float3 V, float2 U, float2 W, float3 N)
{
float3 c=V; float l=dot(c,float3(0.30,0.59,0.11)); c=lerp(l*float3(1.04,1.0,0.94),c,0.62)*(l>0.34?(0.34+(l-0.34)*0.55)/l:1.0);
if(U.x<-0.5){ return lerp(c,l*float3(1.04,1.0,0.90),0.45)*(0.62+0.50*N.r); }
float2 e=U/float2(3.0,3.1); float2 g=frac(e); float h=frac(sin(dot(floor(V*60.0),float3(12.99,78.23,37.7)))*437.58); float la=lerp(0.18,0.32,h);
float pr=1.0-smoothstep(0.30,0.80,max(W.x,W.y)); float2 w=clamp(W*0.7,0.004,0.5);
float f=(smoothstep(0.5-la-w.x,0.5-la+w.x,g.x)-smoothstep(0.5+la-w.x,0.5+la+w.x,g.x))*(smoothstep(0.30-w.y,0.30+w.y,g.y)-smoothstep(0.78-w.y,0.78+w.y,g.y));
f=lerp(la*0.96,f,pr)*step(0.0,U.y);
float d=lerp(0.08,1.0-smoothstep(0.05,0.09+w.y,g.y),pr);
c*=(0.80+0.40*N.g)*(1.0-0.24*smoothstep(0.50,0.72,N.r)); c=lerp(c,float3(0.085,0.110,0.135)+0.08*h,f*0.80); c*=1.0-0.28*d*(1.0-f);
return c*lerp(0.66,1.0,smoothstep(0.0,7.0,U.y));
}
#endif

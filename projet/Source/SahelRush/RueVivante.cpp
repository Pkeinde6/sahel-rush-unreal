#include "RueVivante.h"
#include "Components/InstancedStaticMeshComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "Voiture.h"

static constexpr int32 PosesParPersonne = 25;
static constexpr double HautTrottoir = 0.152; // metres au dessus du sol

ARueVivante::ARueVivante()
{
	PrimaryActorTick.bCanEverTick = true;
	RootComponent = CreateDefaultSubobject<USceneComponent>(TEXT("Racine"));
}

static void Lire(const TArray<float>& Points, const TArray<int32>& Fins, int32 I, sahel::Trace& T)
{
	for (int32 K = I ? Fins[I - 1] : 0; K < Fins[I] && K * 2 + 1 < Points.Num(); ++K)
	{
		T.ajouter({Points[K * 2], Points[K * 2 + 1]});
	}
}

bool ARueVivante::Remplir()
{
	sahel::Plan& P = Vie.plan;
	if (Coin.Num() < 3 || Relief.Num() < 4 || Bouts.Num() != FinsFiles.Num() * 2 || FichesAutos.Num() != MaillagesAutos.Num() * 5 || Poses.Num() != LongueursPas.Num() * PosesParPersonne)
	{
		return false;
	}
	P.x0 = Coin[0];
	P.z0 = Coin[1];
	P.pas = Coin[2];
	P.nx = FMath::RoundToInt(FMath::Sqrt(float(Relief.Num())));
	P.relief.assign(Relief.GetData(), Relief.GetData() + Relief.Num());
	int32 Carrefours = 0;
	for (int32 I = 0; I < FinsFiles.Num(); ++I)
	{
		sahel::Plan::File F;
		F.a = Bouts[I * 2];
		F.b = Bouts[I * 2 + 1];
		Carrefours = FMath::Max(Carrefours, FMath::Max(F.a, F.b) + 1);
		Lire(Files, FinsFiles, I, F.t);
		P.files.push_back(F);
	}
	for (int32 I = 0; I < FinsTrottoirs.Num(); ++I)
	{
		sahel::Trace T;
		Lire(Trottoirs, FinsTrottoirs, I, T);
		P.trottoirs.push_back(T);
	}
	P.relier(Carrefours);
	for (int32 I = 0; I < MaillagesAutos.Num(); ++I)
	{
		Vie.modeles.push_back({FichesAutos[I * 5], FichesAutos[I * 5 + 1], FichesAutos[I * 5 + 2], FichesAutos[I * 5 + 3]});
	}
	for (const float L : LongueursPas)
	{
		Vie.pas.push_back(L);
	}
	return true;
}

void ARueVivante::BeginPlay()
{
	Super::BeginPlay();
	if (!Remplir())
	{
		UE_LOG(LogTemp, Error, TEXT("Rue vivante : donnees incompletes, relancer importer.py"));
		return;
	}
	for (TActorIterator<AVoiture> It(GetWorld()); It; ++It)
	{
		Joueur = *It;
		AddTickPrerequisiteActor(Joueur); // la voiture du joueur bouge d abord
		break;
	}
	const FVector Ou = Joueur ? Joueur->GetActorLocation() : GetActorLocation(); // sa conduite n a peut etre pas encore demarre
	Vie.joueur = sahel::Boite{{Ou.X / 100, Ou.Y / 100}, {0, 1}, 2.25, 2.25};
	Vie.demarrer(NombreAutos, NombrePassants);

	for (UStaticMesh* M : MaillagesAutos)
	{
		UInstancedStaticMeshComponent* S = NewObject<UInstancedStaticMeshComponent>(this);
		S->SetStaticMesh(M);
		S->NumCustomDataFloats = 3;
		S->SetCollisionEnabled(ECollisionEnabled::NoCollision); // les chocs sont calcules par Circulation.h
		S->SetupAttachment(RootComponent);
		S->RegisterComponent();
		Series.Add(S);
	}
	for (const sahel::Auto& A : Vie.autos)
	{
		UInstancedStaticMeshComponent* S = Series[A.modele];
		const int32 N = S->AddInstance(FTransform::Identity, true);
		Rang.Add(N);
		const bool bFixe = FichesAutos[A.modele * 5 + 4] > 0.5f || Teintes.Num() == 0;
		const FLinearColor C = bFixe ? FLinearColor::White : Teintes[A.teinte % Teintes.Num()];
		S->SetCustomDataValue(N, 0, C.R);
		S->SetCustomDataValue(N, 1, C.G);
		S->SetCustomDataValue(N, 2, C.B, true);
	}
	for (int32 I = 0; I < int32(Vie.gens.size()); ++I)
	{
		UStaticMeshComponent* S = NewObject<UStaticMeshComponent>(this);
		S->SetMobility(EComponentMobility::Movable);
		S->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		S->SetupAttachment(RootComponent);
		S->RegisterComponent();
		Corps.Add(S);
		PoseVue.Add(-1);
	}
	bPrete = true;
	Montrer();
}

void ARueVivante::Tick(float Dt)
{
	Super::Tick(Dt);
	if (!bPrete)
	{
		return;
	}
	const double D = FMath::Min(double(Dt), 0.05);
	Vie.avancer(D, Joueur ? Joueur->Boite() : Vie.joueur, Joueur ? Joueur->VitesseSol() : sahel::P2{});
	if (Joueur)
	{
		sahel::P2 N;
		double Trop = 0;
		const int32 I = Vie.touche(Joueur->Boite(), N, Trop);
		if (I >= 0)
		{
			const sahel::Auto& A = Vie.autos[I];
			const double Force = (A.av * A.v - Joueur->VitesseSol()).dot(N);
			Joueur->Choc(N, Trop);
			Vie.percuter(I, N, FMath::Max(0.0, Force));
		}
	}
	Montrer();
}

void ARueVivante::Montrer()
{
	const sahel::Plan& P = Vie.plan;
	for (int32 I = 0; I < int32(Vie.autos.size()); ++I)
	{
		const sahel::Auto& A = Vie.autos[I];
		FTransform T(FQuat::Identity, FVector(0, 0, -100000), FVector::OneVector); // sans trajet : sous la carte
		if (A.file >= 0)
		{
			// les quatre roues suivent la pente
			const sahel::Modele& M = Vie.modeles[A.modele];
			const sahel::P2 L = A.av * (M.l * 0.6), W = A.av.cote() * (M.w * 0.8);
			auto H = [&P](sahel::P2 Q) { return P.haut(Q.x, Q.z); };
			const double Av = H(A.pos + L), Ar = H(A.pos - L), Co = H(A.pos + W), Op = H(A.pos - W);
			const FVector Avant(L.x * 2, L.z * 2, Av - Ar), Travers(W.x * 2, W.z * 2, Co - Op);
			FVector Haut = FVector::CrossProduct(Avant, Travers);
			Haut = Haut.Z < 0 ? -Haut : Haut;
			T = FTransform(FRotationMatrix::MakeFromYZ(Avant, Haut).ToQuat(), FVector(A.pos.x, A.pos.z, (Av + Ar) * 0.5) * 100);
		}
		Series[A.modele]->UpdateInstanceTransform(Rang[I], T, true, false, true);
	}
	for (UInstancedStaticMeshComponent* S : Series)
	{
		S->MarkRenderStateDirty();
	}
	for (int32 I = 0; I < int32(Vie.gens.size()); ++I)
	{
		const sahel::Passant& G = Vie.gens[I];
		UStaticMeshComponent* S = Corps[I];
		S->SetVisibility(G.chemin >= 0);
		if (G.chemin < 0)
		{
			continue;
		}
		const int32 Pose = G.qui * PosesParPersonne + (G.pose < 0 ? PosesParPersonne - 1 : FMath::Min(int32(G.pose * 24), 23));
		if (Pose != PoseVue[I])
		{
			PoseVue[I] = Pose;
			S->SetStaticMesh(Poses[Pose]);
		}
		const FVector Ou(G.pos.x * 100, G.pos.z * 100, (P.haut(G.pos.x, G.pos.z) + HautTrottoir) * 100);
		const FQuat Q = FRotationMatrix::MakeFromYZ(FVector(FMath::Sin(G.cap), FMath::Cos(G.cap), 0), FVector::UpVector).ToQuat();
		S->SetWorldTransform(FTransform(Q, Ou, FVector(G.taille)));
	}
}

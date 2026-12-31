#include "Voiture.h"
#include "Camera/CameraComponent.h"
#include "CollisionQueryParams.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/Engine.h"
#include "Engine/HitResult.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/SpringArmComponent.h"
#include "InputCoreTypes.h"

// Conduite.h : metres, y en haut. Unreal : centimetres, z en haut. Memes axes que importer.py.
static FVector VersUE(const sahel::V3& V) { return FVector(V.x, V.z, V.y); }
static sahel::V3 DeUE(const FVector& V) { return sahel::V3{V.X, V.Z, V.Y}; }

AVoiture::AVoiture()
{
	PrimaryActorTick.bCanEverTick = true;
	AutoPossessPlayer = EAutoReceiveInput::Player0;

	RootComponent = CreateDefaultSubobject<USceneComponent>(TEXT("Racine"));
	Caisse = CreateDefaultSubobject<UStaticMeshComponent>(TEXT("Caisse"));
	Caisse->SetupAttachment(RootComponent);
	Caisse->SetCollisionEnabled(ECollisionEnabled::NoCollision);
	for (int32 I = 0; I < 4; ++I)
	{
		UStaticMeshComponent* R = CreateDefaultSubobject<UStaticMeshComponent>(*FString::Printf(TEXT("Roue%d"), I));
		R->SetupAttachment(RootComponent);
		R->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		Roues.Add(R);
	}
	Bras = CreateDefaultSubobject<USpringArmComponent>(TEXT("Bras"));
	Bras->SetupAttachment(RootComponent);
	Bras->SetUsingAbsoluteRotation(true);
	Bras->SetRelativeLocation(FVector(0, 0, 130));
	Bras->TargetArmLength = 560.f;
	Bras->ProbeSize = 20.f;
	Camera = CreateDefaultSubobject<UCameraComponent>(TEXT("Camera"));
	Camera->SetupAttachment(Bras);
}

void AVoiture::BeginPlay()
{
	Super::BeginPlay();
	Caisse->SetStaticMesh(MaillageCaisse);
	for (int32 I = 0; I < Roues.Num() && I < MaillagesRoues.Num(); ++I)
	{
		Roues[I]->SetStaticMesh(MaillagesRoues[I]);
	}
	sahel::ferrari(C);
	C.sol = [this](double X, double Y, double Z)
	{
		sahel::Sol S;
		FHitResult H;
		FCollisionQueryParams Q(SCENE_QUERY_STAT(SolVoiture), true, this);
		const FVector A(X * 100, Z * 100, Y * 100 + 30);
		if (GetWorld()->LineTraceSingleByChannel(H, A, A - FVector(0, 0, 400), ECC_Visibility, Q) && H.ImpactNormal.Z > 0.3)
		{
			S.touche = true;
			S.haut = H.ImpactPoint.Z / 100;
			S.n = DeUE(H.ImpactNormal);
		}
		return S;
	};
	// pose au sol, meme si le depart est un peu trop haut
	FVector P = GetActorLocation();
	FHitResult H;
	FCollisionQueryParams Q(SCENE_QUERY_STAT(DepartVoiture), true, this);
	if (GetWorld()->LineTraceSingleByChannel(H, P + FVector(0, 0, 200), P - FVector(0, 0, 10000), ECC_Visibility, Q))
	{
		P.Z = H.ImpactPoint.Z;
	}
	Depart = DeUE(P / 100) + sahel::V3{0, 0.3, 0};
	DepartAvant = DeUE(GetActorForwardVector());
	C.placer(Depart, DepartAvant);
	Bras->SetWorldRotation(FRotator(-9, GetActorRotation().Yaw, 0));
	Montrer(0.f);
}

void AVoiture::LireTouches()
{
	const APlayerController* J = Cast<APlayerController>(GetController());
	if (!J)
	{
		return;
	}
	auto T = [J](std::initializer_list<FKey> L)
	{
		for (const FKey& K : L)
		{
			if (J->IsInputKeyDown(K)) return 1.0;
		}
		return 0.0;
	};
	auto Axe = [J](const FKey& K) { return double(J->GetInputAnalogKeyState(K)); };
	double Manche = Axe(EKeys::Gamepad_LeftX);
	Manche = FMath::Abs(Manche) < 0.15 ? 0.0 : Manche;
	C.gaz = FMath::Max(T({EKeys::Up, EKeys::Z, EKeys::W}), Axe(EKeys::Gamepad_RightTriggerAxis));
	C.frein = FMath::Max(T({EKeys::Down, EKeys::S}), Axe(EKeys::Gamepad_LeftTriggerAxis));
	// volant positif = vers la gauche
	C.volant = FMath::Clamp(T({EKeys::Left, EKeys::Q, EKeys::A}) - T({EKeys::Right, EKeys::D}) - Manche, -1.0, 1.0);
	C.frein_main = T({EKeys::SpaceBar, EKeys::Gamepad_FaceButton_Right}) > 0;
	C.veut_nitro = T({EKeys::LeftShift, EKeys::RightShift, EKeys::Gamepad_FaceButton_Bottom}) > 0;
	if (J->WasInputKeyJustPressed(EKeys::R) || J->WasInputKeyJustPressed(EKeys::Gamepad_FaceButton_Top))
	{
		C.placer(Depart, DepartAvant);
	}
}

void AVoiture::Murs(const sahel::V3& Avant)
{
	FCollisionQueryParams Q(SCENE_QUERY_STAT(MursVoiture), true, this);
	const FCollisionShape Boule = FCollisionShape::MakeSphere(85.f);
	for (const double Z : {1.35, 0.0, -1.3})
	{
		// boule a 1,05 m du sol : elle passe au dessus des trottoirs
		const sahel::V3 D = C.B.vers({0, 1.05, Z});
		FHitResult H;
		if (!GetWorld()->SweepSingleByChannel(H, VersUE(Avant + D) * 100, VersUE(C.pos + D) * 100, FQuat::Identity, ECC_Visibility, Boule, Q) || FMath::Abs(H.Normal.Z) > 0.6)
		{
			continue;
		}
		FVector N(H.Normal.X, H.Normal.Y, 0);
		if (!N.Normalize())
		{
			continue;
		}
		const double Trop = H.bStartPenetrating ? H.PenetrationDepth / 100 : FMath::Max(0.0, -FVector::DotProduct(VersUE(C.pos + D) * 100 - H.Location, N) / 100);
		C.heurter(DeUE(N), C.pos + C.B.vers({0, 0.5, Z}), FMath::Min(Trop + 0.01, 1.5));
	}
}

sahel::Boite AVoiture::Boite() const
{
	return {{C.pos.x, C.pos.z}, sahel::P2{C.B.z.x, C.B.z.z}.norm(), 2.25, 1.0};
}

void AVoiture::Choc(sahel::P2 N, double Trop)
{
	const sahel::V3 V{N.x, 0, N.z};
	C.heurter(V, C.pos - V + sahel::V3{0, 0.5, 0}, FMath::Min(Trop, 0.5));
}

void AVoiture::Tick(float Dt)
{
	Super::Tick(Dt);
	LireTouches();
	// pas fixe : la voiture se conduit pareil sur un petit et un gros PC
	constexpr double Pas = 1.0 / 60.0;
	Reste = FMath::Min(Reste + Dt, 0.1);
	while (Reste >= Pas)
	{
		const sahel::V3 Avant = C.pos;
		C.avancer(Pas);
		Murs(Avant);
		Reste -= Pas;
	}
	if (C.pos.y < Depart.y - 60)
	{
		C.placer(Depart, DepartAvant);
	}
	Montrer(Dt);
}

void AVoiture::Montrer(float Dt)
{
	// les maillages gardent l avant sur l axe Y d Unreal (axe z du jeu)
	const FQuat Q = FRotationMatrix::MakeFromYZ(VersUE(C.B.z), VersUE(C.B.y)).ToQuat();
	SetActorLocationAndRotation(VersUE(C.pos + C.vit * Reste) * 100, Q);
	for (int32 I = 0; I < Roues.Num(); ++I)
	{
		const sahel::Roue& R = C.roues[I];
		sahel::V3 X{1, 0, 0}, Y{0, 1, 0}, Z{0, 0, 1};
		const double Br = R.av ? C.angle_av : 0.0;
		Z = sahel::tourner(Z, {0, 1, 0}, Br);
		X = sahel::tourner(X, {0, 1, 0}, Br);
		Y = sahel::tourner(Y, X, R.angle);
		Z = sahel::tourner(Z, X, R.angle);
		Roues[I]->SetRelativeLocationAndRotation(VersUE(R.p + sahel::V3{0, R.c - 0.115, 0}) * 100, FRotationMatrix::MakeFromYZ(VersUE(Z), VersUE(Y)).ToQuat());
	}
	const double V = C.vitesse();
	const FVector Cap = VersUE(C.B.z);
	const FRotator But(-9, FMath::RadiansToDegrees(FMath::Atan2(Cap.Y, Cap.X)), 0);
	Bras->SetWorldRotation(FMath::RInterpTo(Bras->GetComponentRotation(), But, Dt, 5.f));
	Bras->TargetArmLength = float(560.0 + 120.0 * FMath::Clamp(V / 60.0, 0.0, 1.0));
	Camera->SetFieldOfView(float(80.0 + 14.0 * FMath::Clamp(V / 70.0, 0.0, 1.0) + 6.0 * C.feu));
	if (GEngine && Dt > 0)
	{
		GEngine->AddOnScreenDebugMessage(1, 0.f, FColor::White, FString::Printf(TEXT("%d km/h   nitro %d %%"), FMath::RoundToInt(FMath::Abs(V) * 3.6), FMath::RoundToInt(C.nitro * 100)));
	}
}

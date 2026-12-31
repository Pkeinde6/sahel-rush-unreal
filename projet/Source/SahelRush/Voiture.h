// La voiture du joueur : Conduite.h calcule, cette classe lit les touches, touche le decor et montre la voiture.
#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Pawn.h"
#include "Circulation.h"
#include "Conduite.h"
#include "Voiture.generated.h"

class UStaticMesh;
class UStaticMeshComponent;
class USpringArmComponent;
class UCameraComponent;

UCLASS()
class SAHELRUSH_API AVoiture : public APawn
{
	GENERATED_BODY()

public:
	AVoiture();
	virtual void BeginPlay() override;
	virtual void Tick(float Dt) override;

	/** Pour RueVivante : la place au sol, la vitesse, et le choc avec une voiture de la rue */
	sahel::Boite Boite() const;
	sahel::P2 VitesseSol() const { return {C.vit.x, C.vit.z}; }
	void Choc(sahel::P2 N, double Trop);

	/** Remplis par importer.py : caisse, puis les quatre roues dans l ordre de Conduite.h */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TObjectPtr<UStaticMesh> MaillageCaisse;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TArray<TObjectPtr<UStaticMesh>> MaillagesRoues;

private:
	UPROPERTY(VisibleAnywhere, Category = "Sahel Rush")
	TObjectPtr<UStaticMeshComponent> Caisse;

	UPROPERTY(VisibleAnywhere, Category = "Sahel Rush")
	TArray<TObjectPtr<UStaticMeshComponent>> Roues;

	UPROPERTY(VisibleAnywhere, Category = "Sahel Rush")
	TObjectPtr<USpringArmComponent> Bras;

	UPROPERTY(VisibleAnywhere, Category = "Sahel Rush")
	TObjectPtr<UCameraComponent> Camera;

	sahel::Conduite C;
	sahel::V3 Depart, DepartAvant;
	double Reste = 0.0;

	void LireTouches();
	void Murs(const sahel::V3& Avant);
	void Montrer(float Dt);
};

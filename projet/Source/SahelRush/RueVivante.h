// Montre dans Unreal la circulation et les passants calcules par Circulation.h. Rempli par importer.py.
#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "Circulation.h"
#include "RueVivante.generated.h"

class AVoiture;
class UInstancedStaticMeshComponent;
class UStaticMesh;
class UStaticMeshComponent;

UCLASS()
class SAHELRUSH_API ARueVivante : public AActor
{
	GENERATED_BODY()

public:
	ARueVivante();
	virtual void BeginPlay() override;
	virtual void Tick(float Dt) override;

	/** Coin nord ouest x, z, puis ecart entre deux points du relief, en metres */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TArray<float> Coin;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TArray<float> Relief;
	/** x, z, x, z... ; Fins : ou s arrete chaque trajet, compte en points */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TArray<float> Files;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TArray<int32> FinsFiles;
	/** carrefour de depart et d arrivee de chaque file */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TArray<int32> Bouts;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TArray<float> Trottoirs;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TArray<int32> FinsTrottoirs;

	/** Par modele : demi longueur, demi largeur, vitesse, part du trafic, 1 si sa peinture est deja faite */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TArray<float> FichesAutos;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TArray<TObjectPtr<UStaticMesh>> MaillagesAutos;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TArray<FLinearColor> Teintes;

	/** 25 maillages par personne : 24 poses de marche, puis debout */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TArray<TObjectPtr<UStaticMesh>> Poses;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	TArray<float> LongueursPas;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	int32 NombreAutos = 28;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Sahel Rush")
	int32 NombrePassants = 90;

private:
	UPROPERTY(Transient)
	TArray<TObjectPtr<UInstancedStaticMeshComponent>> Series;
	UPROPERTY(Transient)
	TArray<TObjectPtr<UStaticMeshComponent>> Corps;
	UPROPERTY(Transient)
	TObjectPtr<AVoiture> Joueur;

	sahel::Rue Vie;
	TArray<int32> Rang;     // place de chaque voiture dans sa serie
	TArray<int32> PoseVue;
	bool bPrete = false;

	bool Remplir();
	void Montrer();
};

using UnityEngine;
using System.Collections;

public class StationaryEnemy : EnemyBase
{
    public enum AttackType { Sequential, Spread, Both, Random }

    [Header("Shooting Settings")]
    public GameObject projectilePrefab;
    public Transform firePoint;
    public float shootInterval = 2f;
    public float projectileSpeed = 20f;
    public float gravity = 9.81f;
    public float launchAngle = 30f;

    [Header("Attack Type")]
    public AttackType currentAttackType = AttackType.Sequential;
    public int projectilesPerAttack = 3;
    public float spreadAngle = 10f;
    public float burstInterval = 0.2f;

    [Header("Detection Settings")]
    public float detectionRange = 20f;
    public float fieldOfView = 120f;

    [Header("Animation Settings")]
    public Transform meshToAnimate;
    public float animationDuration = 0.4f;
    public float squishScale = 0.7f;

    private float shootTimer;

    protected override void Update()
    {
        if (player == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (distanceToPlayer <= detectionRange && IsPlayerInFOV())
        {
            RotateTowardsPlayer();
            shootTimer -= Time.deltaTime;
            if (shootTimer <= 0f)
            {
                PerformAttack();
                shootTimer = shootInterval;
            }
        }
    }

    private void PerformAttack()
    {
        switch (currentAttackType)
        {
            case AttackType.Sequential:
                StartCoroutine(ShootBurst());
                break;
            
            case AttackType.Spread:
                ShootSpread();
                break;
            
            case AttackType.Both:
                // ⭐ This is the new 'burst of spreads' attack type
                StartCoroutine(ShootSpreadBurst());
                break;
            
            case AttackType.Random:
                int randomIndex = Random.Range(0, 3);
                if (randomIndex == 0) StartCoroutine(ShootBurst());
                else if (randomIndex == 1) ShootSpread();
                else if (randomIndex == 2) StartCoroutine(ShootSpreadBurst());
                break;
        }
    }

    private bool IsPlayerInFOV()
    {
        Vector3 toPlayer = (player.position - transform.position).normalized;
        float angle = Vector3.Angle(transform.forward, toPlayer);
        return angle <= fieldOfView / 2f;
    }

    private void RotateTowardsPlayer()
    {
        Vector3 toPlayer = player.position - transform.position;
        if (toPlayer.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
    }

    #region Attack Methods

    private void ShootSpread()
    {
        StartCoroutine(AnimateSquish());
        Rigidbody playerRb = player.GetComponent<Rigidbody>();
        Vector3 predictedTarget = PredictPlayerPositionIterative(firePoint.position, player.position, playerRb?.linearVelocity ?? Vector3.zero, projectileSpeed);

        Vector3 baseDirection = (predictedTarget - firePoint.position).normalized;
        float distance = Vector3.Distance(firePoint.position, predictedTarget);

        for (int i = 0; i < projectilesPerAttack; i++)
        {
            float angleOffset = (i - projectilesPerAttack / 2f) * spreadAngle;
            Vector3 rotatedDir = Quaternion.Euler(0, angleOffset, 0) * baseDirection;
            Vector3 targetPos = firePoint.position + rotatedDir * distance;
            
            SpawnProjectile(targetPos);
        }
    }

    private IEnumerator ShootBurst()
    {
        StartCoroutine(AnimateSquish());
        Rigidbody playerRb = player.GetComponent<Rigidbody>();

        for (int i = 0; i < projectilesPerAttack; i++)
        {
            Vector3 predictedTarget = PredictPlayerPositionIterative(firePoint.position, player.position, playerRb?.linearVelocity ?? Vector3.zero, projectileSpeed);
            Vector3 direction = (predictedTarget - firePoint.position).normalized;
            Vector3 targetPos = firePoint.position + direction * Vector3.Distance(firePoint.position, predictedTarget);

            SpawnProjectile(targetPos);
            yield return new WaitForSeconds(burstInterval);
        }
    }

    // ⭐ NEW METHOD for the 'Both' attack type
    private IEnumerator ShootSpreadBurst()
    {
        for (int i = 0; i < projectilesPerAttack; i++)
        {
            ShootSpread(); // This will fire a spread shot
            yield return new WaitForSeconds(burstInterval); // Wait before the next one
        }
    }

    #endregion

    private void SpawnProjectile(Vector3 targetPos)
    {
        if (!projectilePrefab || !firePoint) return;

        GameObject projObj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
        Rigidbody projRb = projObj.GetComponent<Rigidbody>();
        
        if (projRb != null)
        {
            Vector3 launchVelocity = CalculateArcVelocity(firePoint.position, targetPos);
            projRb.linearVelocity = launchVelocity;
        }
    }

    private Vector3 PredictPlayerPositionIterative(Vector3 shooterPos, Vector3 targetPos, Vector3 targetVelocity, float projectileSpeed, int iterations = 3)
    {
        Vector3 predicted = targetPos;
        for (int i = 0; i < iterations; i++)
        {
            Vector3 toTarget = predicted - shooterPos;
            float travelTime = toTarget.magnitude / projectileSpeed;
            predicted = targetPos + targetVelocity * travelTime;
        }
        return predicted;
    }
    
    private Vector3 CalculateArcVelocity(Vector3 startPoint, Vector3 targetPoint)
    {
        float G = gravity;
        Vector3 toTarget = targetPoint - startPoint;
        Vector3 toTargetXZ = new Vector3(toTarget.x, 0f, toTarget.z);
        float distanceXZ = toTargetXZ.magnitude;
        float distanceY = toTarget.y;

        float timeToTarget = distanceXZ / (projectileSpeed * Mathf.Cos(launchAngle * Mathf.Deg2Rad));

        float velY = (distanceY / timeToTarget) + (0.5f * G * timeToTarget);

        Vector3 velXZ = toTargetXZ.normalized * (projectileSpeed * Mathf.Cos(launchAngle * Mathf.Deg2Rad));

        return velXZ + new Vector3(0, velY, 0);
    }
    
    private IEnumerator AnimateSquish()
    {
        if (meshToAnimate == null) yield break;

        Vector3 originalScale = meshToAnimate.localScale;
        Vector3 squishTarget = new Vector3(originalScale.x * (1f + (1f - squishScale) * 0.5f), originalScale.y * squishScale, originalScale.z * (1f + (1f - squishScale) * 0.5f));
        Vector3 overshootUp = new Vector3(originalScale.x * 0.9f, originalScale.y * 1.15f, originalScale.z * 0.9f);

        float halfDuration = animationDuration / 2f;

        float timer = 0f;
        while (timer < halfDuration)
        {
            timer += Time.deltaTime;
            float progress = timer / halfDuration;
            float easedProgress = progress * progress;

            meshToAnimate.localScale = Vector3.Lerp(originalScale, squishTarget, easedProgress);
            yield return null;
        }
        meshToAnimate.localScale = squishTarget; 

        timer = 0f;
        while (timer < halfDuration)
        {
            timer += Time.deltaTime;
            float progress = timer / halfDuration;

            if (progress < 0.7f)
            {
                meshToAnimate.localScale = Vector3.Lerp(squishTarget, overshootUp, progress / 0.7f);
            }
            else
            {
                meshToAnimate.localScale = Vector3.Lerp(overshootUp, originalScale, (progress - 0.7f) / 0.3f);
            }
            yield return null;
        }
        
        meshToAnimate.localScale = originalScale;
    }
}
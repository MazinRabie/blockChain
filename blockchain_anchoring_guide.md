# 🔗 Blockchain Contract Anchoring: The Technical Process

This document explains exactly how your **EContract** hashes are permanently secured on the Bitcoin blockchain using **OpenTimestamps**.

---

## 1. File Hashing (The Fingerprint)
When you submit a PDF to the system, our `HashingService` creates a **SHA-256 Fingerprint**.
> [!NOTE]
> Even changing a single character in the PDF will result in a completely different hash. This ensures the **integrity** of the document.

## 2. Calendar Submission & Aggregation
We don't put your hash directly on the blockchain because it’s too expensive ($50+ per file). Instead, we send it to an **OpenTimestamps Calendar Server**.
- The server takes **thousands** of hashes from different users.
- It pairs them into a **Merkle Tree** (a mathematical pyramid).
- It combines them over and over until it reaches one single **Merkle Root**.

## 3. The 10-Minute Waiting Room (The Mempool)
The calendar server broadcasts a transaction containing that single **Merkle Root** to the Bitcoin network. It sits in the **Mempool** (waiting room) for a few minutes while miners compete to solve the block.

> [!TIP]
> This waiting period is why you see "Pending" for about an hour after submitting a file.

## 4. Bitcoin Commitment (The OP_RETURN)
A miner (like AntPool) mines a block and includes the transaction. 
The Merkle Root is burned into the blockchain using an **OP_RETURN** script.
- **Transaction ID:** `2f44faffb5ab0c5b776b759e7353fc3cb9a27075895d9efe9dfae1e611789ce6`
- **Script:** `OP_RETURN OP_PUSHBYTES_32 c2599bf24b0f86525cf241351fc30df869ccff1f1ea253be5515cd55b4372270`

## 5. The .ots Proof File (The Recipe)
Your `.ots` file is the most critical part. It doesn't just contain your hash; it contains the **mathematical path** from your file to the Bitcoin Merkle Root.

Think of it as a recipe:
1. Start with **File Hash A**.
2. Add **Hash B** (from someone else).
3. Hash them together to get **Hash C**.
4. ...repeat 20 times...
5. The result **must** match the **Merkle Root** on the blockchain.

## 6. Verification (The Proof)
When you verify, the system executes that 20-step recipe.
1. If the final number matches the `OP_RETURN` on the Bitcoin blockchain in Block #941919...
2. ...then the **Document exists mathematically** and was created before that date.
3. **Verdict:** ✅ **SUCCESS!**

---

> [!IMPORTANT]
> Because it is mathematically impossible to reverse-engineer a SHA-256 hash, no one in the world—not even the calendar server—can fake this proof after it’s been mined into a Bitcoin block.

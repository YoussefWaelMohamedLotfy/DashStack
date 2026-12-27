import * as cli from 'cli';
import * as run from 'run';

async function checkSync() {
  const prNumber = String(run.Source?.id ?? '').trim();
  if (!prNumber) {
    return {
      port: 'conflict',
      output: { reason: 'No pull request number available for branch sync check.', head: '' },
    };
  }

  const view = await cli.Run(`gh pr view ${prNumber} --json mergeable,mergeStateStatus,headRefName,baseRefName,headRefOid,state`);
  if (view.exitCode !== 0) {
    return {
      port: 'conflict',
      output: {
        reason: `Failed to inspect PR #${prNumber} merge status: ${(view.stderr || view.stdout).slice(-1200)}`,
        head: '',
      },
    };
  }

  const pr = JSON.parse(view.stdout);
  if (pr.state !== 'OPEN') {
    return {
      port: 'conflict',
      output: {
        reason: `PR #${prNumber} is ${pr.state}; cannot update or merge.`,
        head: pr.headRefOid ?? '',
      },
    };
  }

  if (pr.mergeable === 'CONFLICTING' || pr.mergeStateStatus === 'DIRTY') {
    return {
      port: 'conflict',
      output: {
        reason: `PR #${prNumber} (\`${pr.headRefName}\` → \`${pr.baseRefName}\`) has merge conflicts (mergeable=${pr.mergeable}, state=${pr.mergeStateStatus}). Aborted without changing functionality.`,
        head: pr.headRefOid ?? '',
      },
    };
  }

  if (pr.mergeStateStatus === 'BEHIND') {
    // Update PR branch non-destructively via GitHub (never alters functionality or force-pushes).
    const upd = await cli.Run(`gh pr update-branch ${prNumber}`);
    if (upd.exitCode !== 0) {
      return {
        port: 'conflict',
        output: {
          reason: `Updating PR #${prNumber} (\`${pr.headRefName}\` from \`${pr.baseRefName}\`) failed — likely a conflict. Aborted without changing functionality.\n\n${(upd.stderr || upd.stdout).slice(-1200)}`,
          head: pr.headRefOid ?? '',
        },
      };
    }

    const refreshed = await cli.Run(`gh pr view ${prNumber} --json headRefOid`);
    const head = refreshed.exitCode === 0
      ? (JSON.parse(refreshed.stdout).headRefOid ?? pr.headRefOid ?? '')
      : (pr.headRefOid ?? '');
    return {
      port: 'pass',
      output: {
        summary: `Branch \`${pr.headRefName}\` cleanly updated from \`${pr.baseRefName}\` without conflicts.`,
        head,
        updated: true,
      },
    };
  }

  return {
    port: 'pass',
    output: {
      summary: `Branch \`${pr.headRefName}\` is up to date with \`${pr.baseRefName}\` (mergeable=${pr.mergeable}, state=${pr.mergeStateStatus}).`,
      head: pr.headRefOid ?? '',
      updated: false,
    },
  };
}

export const result = await checkSync();

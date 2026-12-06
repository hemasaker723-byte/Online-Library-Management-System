import { useState } from "react";

import { Card, EmptyState, fieldClass, ResultNotice } from "@/components/library-ui";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import type { MembershipType, User } from "@/data/mock-data";
import { apiActions, useAction, useLibrary } from "@/lib/library-store";

function PolicyForm({ type }: { type: MembershipType }) {
  const { result, act } = useAction();
  const [values, setValues] = useState({
    borrowingLimit: String(type.borrowingLimit),
    loanPeriodDays: String(type.loanPeriodDays),
    fineRatePerDay: String(type.fineRatePerDay),
  });

  return (
    <Card>
      <div className="flex items-center justify-between gap-2">
        <h3 className="font-serif text-xl font-semibold text-primary">{type.name}</h3>
        {type.isDefault && (
          <span className="rounded-sm bg-muted px-2 py-0.5 text-xs font-medium text-muted-foreground">
            Default for new members
          </span>
        )}
      </div>

      <form
        className="mt-4 space-y-4"
        onSubmit={(event) => {
          event.preventDefault();
          void act(() =>
            apiActions.updatePolicy(type.id, {
              borrowingLimit: Number(values.borrowingLimit),
              loanPeriodDays: Number(values.loanPeriodDays),
              fineRatePerDay: Number(values.fineRatePerDay),
            }),
          );
        }}
      >
        <div className="grid gap-4 sm:grid-cols-3">
          <div>
            <Label htmlFor={`limit-${type.id}`}>Borrowing limit</Label>
            <Input
              id={`limit-${type.id}`}
              type="number"
              min={1}
              max={50}
              required
              className="mt-1.5"
              value={values.borrowingLimit}
              onChange={(event) => setValues((v) => ({ ...v, borrowingLimit: event.target.value }))}
            />
          </div>
          <div>
            <Label htmlFor={`period-${type.id}`}>Loan period (days)</Label>
            <Input
              id={`period-${type.id}`}
              type="number"
              min={1}
              max={365}
              required
              className="mt-1.5"
              value={values.loanPeriodDays}
              onChange={(event) => setValues((v) => ({ ...v, loanPeriodDays: event.target.value }))}
            />
          </div>
          <div>
            <Label htmlFor={`fine-${type.id}`}>Fine rate per day</Label>
            <Input
              id={`fine-${type.id}`}
              type="number"
              step="0.5"
              min={0}
              max={1000}
              required
              className="mt-1.5"
              value={values.fineRatePerDay}
              onChange={(event) => setValues((v) => ({ ...v, fineRatePerDay: event.target.value }))}
            />
          </div>
        </div>

        <ResultNotice result={result} />

        <Button type="submit" size="sm">
          Save {type.name} policy
        </Button>
      </form>
    </Card>
  );
}

function MemberTypeRow({ member, types }: { member: User; types: MembershipType[] }) {
  const [selectedTypeId, setSelectedTypeId] = useState(member.membershipTypeId ?? types[0]?.id ?? "");
  const { result, act } = useAction();
  const [saving, setSaving] = useState(false);

  const handleSave = async () => {
    if (!selectedTypeId) return;
    setSaving(true);
    try {
      await act(() => apiActions.updateMemberMembershipType(member.id, selectedTypeId));
    } finally {
      setSaving(false);
    }
  };

  return (
    <TableRow>
      <TableCell className="font-medium">{member.name}</TableCell>
      <TableCell>{member.universityId}</TableCell>
      <TableCell className="min-w-48">
        <select
          aria-label={`Membership type for ${member.name}`}
          className={`${fieldClass} h-9`}
          value={selectedTypeId}
          onChange={(event) => setSelectedTypeId(event.target.value)}
        >
          {types.map((t) => (
            <option key={t.id} value={t.id}>
              {t.name}
            </option>
          ))}
        </select>
      </TableCell>
      <TableCell className="text-right">
        <div className="flex flex-col items-end gap-1.5">
          <Button
            type="button"
            size="sm"
            variant="outline"
            disabled={saving || selectedTypeId === member.membershipTypeId}
            onClick={() => void handleSave()}
          >
            {saving ? "Saving..." : "Update"}
          </Button>
          {result && (
            <span className={`text-xs ${result.ok ? "text-green-700" : "text-destructive"}`}>
              {result.ok ? result.message : result.reason}
            </span>
          )}
        </div>
      </TableCell>
    </TableRow>
  );
}

export function Policies() {
  const { data } = useLibrary();
  const members = data.users
    .filter((u) => u.role === "member")
    .sort((a, b) => a.name.localeCompare(b.name));

  return (
    <section aria-labelledby="policies-heading" className="space-y-8">
      <div className="space-y-4">
        <div>
          <h2 id="policies-heading" className="text-2xl font-semibold">
            Policies
          </h2>
          <p className="mt-1 text-sm text-muted-foreground">
            Changes apply to new loans and new fines from the time they are saved.
          </p>
        </div>

        <div className="space-y-4">
          {data.membershipTypes.map((type) => (
            <PolicyForm key={type.id} type={type} />
          ))}
        </div>
      </div>

      {/* Assign or change any registered member's membership type */}
      <div className="space-y-4">
        <div>
          <h3 className="text-xl font-semibold text-primary">Member Membership Types</h3>
          <p className="mt-1 text-sm text-muted-foreground">
            New members start as Undergraduate. Change any member&apos;s membership type below.
          </p>
        </div>

        {members.length === 0 ? (
          <EmptyState>No registered members yet.</EmptyState>
        ) : (
          <Card className="overflow-x-auto p-0 sm:p-0">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Member</TableHead>
                  <TableHead>University ID</TableHead>
                  <TableHead>Membership Type</TableHead>
                  <TableHead className="text-right">Action</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {members.map((member) => (
                  <MemberTypeRow key={member.id} member={member} types={data.membershipTypes} />
                ))}
              </TableBody>
            </Table>
          </Card>
        )}
      </div>
    </section>
  );
}

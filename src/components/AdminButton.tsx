import { useQuery } from "@tanstack/react-query";
import { Link, useLocation } from "@tanstack/react-router";
import { Shield } from "lucide-react";
import { getAdminAccess } from "@/lib/api";
import { Button } from "@/components/ui/button";

export function AdminButton() {
  const pathname = useLocation({ select: (location) => location.pathname });
  const { data } = useQuery({
    queryKey: ["admin-access", pathname],
    queryFn: getAdminAccess,
    staleTime: 0,
    gcTime: 0,
    retry: false,
  });
  if (!data?.isAdmin) return null;
  return (
    <div className="mx-auto flex max-w-5xl justify-end px-6">
      <Button asChild variant="ghost" size="sm">
        <Link to="/admin">
          <Shield className="size-4" aria-hidden />
          Admin
        </Link>
      </Button>
    </div>
  );
}

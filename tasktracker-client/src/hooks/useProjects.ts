
import { useQuery } from "@tanstack/react-query";
import { useAuth } from "../auth/AuthContext";
import { getProjects } from "../api/projectApi";

export function useProjects() {
  const { token, userId } = useAuth();

  return useQuery({
    queryKey: ["projects", userId],
    queryFn: ({ signal }) => getProjects(token!, signal),
    enabled: Boolean(token && userId),
  });
}

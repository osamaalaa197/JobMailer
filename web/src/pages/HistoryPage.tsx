import { useEffect, useState } from "react";
import {
  Alert,
  Box,
  Button,
  Chip,
  LinearProgress,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Typography
} from "@mui/material";
import { api, getApiErrorMessage } from "../api/client";
import { useFeedback } from "../context/FeedbackContext";
import type { ApplicationRecord, ScheduledEmailRecord } from "../types";

function formatDate(value: string): string {
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleString();
}

export default function HistoryPage() {
  const { notify } = useFeedback();
  const [applications, setApplications] = useState<ApplicationRecord[]>([]);
  const [scheduled, setScheduled] = useState<ScheduledEmailRecord[]>([]);
  const [loading, setLoading] = useState(true);
  const [cancellingId, setCancellingId] = useState<number | null>(null);

  useEffect(() => {
    let cancelled = false;

    const load = async () => {
      try {
        const [appResponse, schedResponse] = await Promise.all([
          api.get<ApplicationRecord[]>("/applications"),
          api.get<ScheduledEmailRecord[]>("/email/scheduled")
        ]);
        if (!cancelled) {
          setApplications(appResponse.data);
          setScheduled(schedResponse.data);
        }
      } catch (error) {
        if (!cancelled) {
          notify(getApiErrorMessage(error), "error");
        }
      } finally {
        if (!cancelled) {
          setLoading(false);
        }
      }
    };

    void load();
    return () => {
      cancelled = true;
    };
  }, [notify]);

  const handleCancel = async (id: number) => {
    setCancellingId(id);
    try {
      await api.delete(`/email/scheduled/${id}`);
      setScheduled((current) => current.filter((item) => item.id !== id));
      notify("Scheduled email cancelled.");
    } catch (error) {
      notify(getApiErrorMessage(error), "error");
    } finally {
      setCancellingId(null);
    }
  };

  return (
    <Box>
      <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
        <Typography variant="h4">Sent applications</Typography>
        {applications.length > 0 && (
          <Chip size="small" label={applications.length} variant="outlined" />
        )}
      </Stack>
      <Typography color="text.secondary" sx={{ mb: 3 }}>
        Every application sent through JobMailer is recorded here. Open status is approximate and
        depends on the recipient loading images.
      </Typography>

      {loading ? (
        <LinearProgress />
      ) : applications.length === 0 ? (
        <Alert severity="info">
          Nothing sent yet. Applications you send will be listed here.
        </Alert>
      ) : (
        <TableContainer component={Paper} variant="outlined">
          <Table size="small" sx={{ minWidth: 820 }}>
            <TableHead>
              <TableRow>
                <TableCell>Company</TableCell>
                <TableCell>Role</TableCell>
                <TableCell>Profile</TableCell>
                <TableCell>To</TableCell>
                <TableCell>Sent</TableCell>
                <TableCell>Status</TableCell>
                <TableCell>Opens</TableCell>
                <TableCell>Last opened</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {applications.map((application) => (
                <TableRow key={application.id} hover>
                  <TableCell>{application.company ?? "—"}</TableCell>
                  <TableCell>{application.jobTitle ?? application.profileTitle}</TableCell>
                  <TableCell>{application.profileTitle}</TableCell>
                  <TableCell>{application.toEmail}</TableCell>
                  <TableCell>{formatDate(application.sentAt)}</TableCell>
                  <TableCell>
                    <Chip
                      label={application.opened ? "Opened" : "Not opened"}
                      color={application.opened ? "success" : "default"}
                      size="small"
                      variant={application.opened ? "filled" : "outlined"}
                    />
                  </TableCell>
                  <TableCell>{application.openCount}</TableCell>
                  <TableCell>
                    {application.lastOpenedAt ? formatDate(application.lastOpenedAt) : "—"}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}

      <Box sx={{ mt: 4 }}>
        <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
          <Typography variant="h5">Scheduled emails</Typography>
          {scheduled.length > 0 && (
            <Chip size="small" label={scheduled.length} variant="outlined" />
          )}
        </Stack>
        <Typography color="text.secondary" sx={{ mb: 2 }}>
          Emails scheduled to be sent later. They are sent automatically at the chosen time.
        </Typography>

        {scheduled.length === 0 ? (
          <Alert severity="info">No scheduled emails.</Alert>
        ) : (
          <TableContainer component={Paper} variant="outlined">
            <Table size="small" sx={{ minWidth: 720 }}>
              <TableHead>
                <TableRow>
                  <TableCell>To</TableCell>
                  <TableCell>Subject</TableCell>
                  <TableCell>Profile</TableCell>
                  <TableCell>Scheduled for</TableCell>
                  <TableCell>Status</TableCell>
                  <TableCell align="right">Action</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {scheduled.map((item) => (
                  <TableRow key={item.id} hover>
                    <TableCell>{item.toEmail}</TableCell>
                    <TableCell>{item.subject}</TableCell>
                    <TableCell>{item.profileId}</TableCell>
                    <TableCell>{formatDate(item.scheduledAt)}</TableCell>
                    <TableCell>
                      <Chip
                        label={item.status}
                        color={item.status === "Pending" ? "primary" : "default"}
                        size="small"
                        variant="outlined"
                      />
                    </TableCell>
                    <TableCell align="right">
                      {item.status === "Pending" && (
                        <Button
                          size="small"
                          color="error"
                          onClick={() => {
                            void handleCancel(item.id);
                          }}
                          disabled={cancellingId === item.id}
                        >
                          {cancellingId === item.id ? "Cancelling..." : "Cancel"}
                        </Button>
                      )}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        )}
      </Box>
    </Box>
  );
}

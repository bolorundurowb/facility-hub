import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { IssuesService } from '../../services';
import { cilLightbulb } from '@coreui/icons';
import { IssueRes } from '../../models';
import {
  mapIssueCategoryToText,
  mapIssuePriorityToColour,
  mapIssueStatusToBadgeClass,
  mapIssueStatusToText
} from '../../utils';

@Component({
    selector: 'fh-dashboard-issues',
    templateUrl: './issues.component.html',
    styleUrl: './issues.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class IssuesComponent implements OnInit {
  isLoading = true;
  loadError: string | undefined;

  issues: Array<IssueRes> = [];
  icons = { cilLightbulb };

  constructor(
    title: Title,
    private issueService: IssuesService) {
    title.setTitle('Issues | Facility Hub');
  }

  protected readonly getIssueBadgeClass = mapIssueStatusToBadgeClass;
  protected readonly mapIssueStatusToText = mapIssueStatusToText;
  protected readonly mapIssuePriorityToColour = mapIssuePriorityToColour;
  protected readonly mapIssueCategoryToText = mapIssueCategoryToText;

  async ngOnInit() {
    await this.load();
  }

  async load() {
    this.isLoading = true;
    this.loadError = undefined;

    try {
      this.issues = await this.issueService.getAll();
    } catch (e: any) {
      this.loadError = typeof e === 'string' ? e : 'Issues could not be loaded.';
    } finally {
      this.isLoading = false;
    }
  }
}

import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { IssuesService } from '../../services';
import { cilLightbulb } from '@coreui/icons';
import { IssueRes } from '../../models';
import { Router } from '@angular/router';
import {
  mapIssueCategoryToText,
  mapIssuePriorityToColour,
  mapIssueStatusToColour,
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

  issues: Array<IssueRes> = [];
  icons = { cilLightbulb };

  constructor(title: Title, private issueService: IssuesService, private router: Router) {
    title.setTitle('Issues | Facility Hub');
  }

  protected readonly getIssueColour = mapIssueStatusToColour;

  async ngOnInit() {
    this.issues = await this.issueService.getAll();
    this.isLoading = false;
  }

  async goToDetails(issue: IssueRes) {
    await this.router.navigate([ 'dashboard', 'issues', issue.id ]);
  }

  protected readonly mapIssueStatusToText = mapIssueStatusToText;

  protected readonly mapIssuePriorityToColour = mapIssuePriorityToColour;

  protected readonly mapIssueCategoryToText = mapIssueCategoryToText;
}
